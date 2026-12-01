# Design

A claims platform for motor and property insurance. Claimants report an incident, track their claim, answer information requests and receive a decision. Claims officers pick up claims, assess them, settle or reject them, and see team workload and outstanding liability exposure. One Angular app serves both roles.

## 1. Architecture

**One backend service (modular monolith)** with a Kafka consumer running inside the same process.

Why one service: one team, one database, one deploy. Every claim operation needs the same data (claim, policy, officer), so splitting into services would add network calls and distributed consistency without solving a real problem at this size. Kafka still decouples *side effects* (notifications) from the request, so a notifications module could later move into its own service without changing the producer.

```mermaid
flowchart LR
    UI[Angular app<br/>claimant + officer] -- REST / JSON + JWT --> API
    subgraph API[Claims API .NET 10]
        C[Controllers] --> S[ClaimService]
        S --> DB[(PostgreSQL)]
        S -- publish after save --> P[KafkaEventPublisher]
        K[ClaimEventsConsumer<br/>BackgroundService] --> H[ClaimEventHandler]
        H --> DB
    end
    P --> T[[Kafka topic<br/>claims.events]]
    T --> K
```

## 2. Entities

| Entity | Key fields | Notes |
|---|---|---|
| User | Id, FullName, Email, PasswordHash, Role (Claimant / Officer) | Demo users are seeded; no sign-up |
| Policy | Id, PolicyNumber, HolderId, Type (Motor / Property), Market, Currency, CoverageLimit, StartDate, EndDate | A claim must be on the claimant's own active policy |
| Claim | Id, ClaimNumber, PolicyId, ClaimantId, AssignedOfficerId?, Type, IncidentDate, Location, Description, EstimatedAmount, ReserveAmount, SettledAmount?, RejectionReason?, Status, SubmittedAt, DecidedAt?, UpdatedAt | Type is copied from the policy at submit; ReserveAmount starts at min(EstimatedAmount, CoverageLimit) |
| InfoRequest | Id, ClaimId, RequestedById, Question, RequestedAt, Response?, RespondedAt? | Supports several rounds of questions |
| ClaimStatusChange | Id, ClaimId, FromStatus, ToStatus, ActorId, Note?, ChangedAt | Timeline and audit trail |
| Notification | Id, UserId, ClaimId, Message, CreatedAt, IsRead | Created by the Kafka consumer |
| ProcessedEvent | EventId (PK), ProcessedAt | Makes the consumer idempotent |

Enums are stored as strings. Money is `decimal(18,2)`.

```mermaid
erDiagram
    USER ||--o{ POLICY : holds
    USER ||--o{ CLAIM : submits
    USER |o--o{ CLAIM : "is assigned"
    POLICY ||--o{ CLAIM : covers
    CLAIM ||--o{ INFO_REQUEST : has
    CLAIM ||--o{ CLAIM_STATUS_CHANGE : records
    USER ||--o{ NOTIFICATION : receives
    CLAIM ||--o{ NOTIFICATION : about
```

## 3. Claim statuses and transitions

```mermaid
stateDiagram-v2
    [*] --> Submitted : claimant submits
    Submitted --> UnderReview : officer assigns to self
    UnderReview --> InfoRequested : officer requests info
    InfoRequested --> UnderReview : claimant responds
    UnderReview --> Settled : officer settles (amount)
    UnderReview --> Rejected : officer rejects (reason)
    InfoRequested --> Rejected : officer rejects (no response)
    Settled --> [*]
    Rejected --> [*]
```

Rules enforced in `ClaimService` (one place, unit tested):

- Only the assigned officer can request info, settle, reject or adjust the reserve.
- The reserve can only be adjusted while the claim is open (`UnderReview` or `InfoRequested`). It must be greater than 0 and not above the policy's coverage limit.
- Assign only works on an unassigned `Submitted` claim (two officers cannot both take it).
- Settled amount must be greater than 0 and not above the policy's coverage limit.
- Rejection needs a reason. Settled and Rejected are final.
- Any other transition returns **409 Conflict**, e.g. settling a rejected claim.

## 4. Synchronous (REST) vs event-driven (Kafka)

| REST: the user waits for the answer | Kafka: happens afterwards, someone else reacts |
|---|---|
| Login, submit claim (claimant needs the claim number now), view claims, assign, request info, respond, settle, reject, dashboard | `ClaimSubmitted`, `ClaimAssigned`, `InfoRequested`, `InfoProvided`, `ClaimSettled`, `ClaimRejected` → notifications for claimant or officer |

Every state change is **saved to the database first, then published**. Topic `claims.events`, message key = ClaimId (keeps events for one claim in order). Event: `EventId, Type, ClaimId, ClaimantId, OfficerId?, OccurredAt`.

Known gap: if the app crashes between commit and publish, the event is lost. A transactional outbox would fix this; it is left out for time. Kafka can deliver an event more than once, so the consumer records `EventId` in `ProcessedEvent` and skips duplicates.

```mermaid
sequenceDiagram
    actor C as Claimant
    participant UI as Angular
    participant API as ClaimsController
    participant S as ClaimService
    participant DB as PostgreSQL
    participant K as Kafka
    participant H as ClaimEventHandler
    C->>UI: Fill "Report a claim"
    UI->>API: POST /api/claims (JWT)
    API->>S: SubmitAsync(claimantId, request)
    S->>DB: Check policy is the claimant's and active
    S->>DB: Insert Claim (Submitted, reserve = min(estimate, limit)) + status change
    S->>K: Publish ClaimSubmitted
    S-->>API: Claim
    API-->>UI: 201 Created { claimNumber, status }
    UI-->>C: Show claim number
    K->>H: ClaimSubmitted
    H->>DB: Skip if EventId processed, else insert Notification for officers
```

## 5. Frontend–backend contract

- **The backend owns the contract.** DTOs are separate from entities and are published as OpenAPI at `/swagger`. Angular has TypeScript interfaces that mirror the DTOs.
- JSON, enums as strings, money as a number plus `currency`.
- Errors use ProblemDetails: 400 validation, 401/403 auth, 404 not found (including another claimant's claim), 409 invalid status change.
- JWT in the `Authorization: Bearer` header carries the user id and role. Claimants can only ever read their own claims.
- Login is limited to 5 failed attempts per email + IP per minute, then returns **429**. Only failures count, and a successful login clears the count. Keying on email + IP means an attacker can't lock out a real user from elsewhere, and an office sharing one IP isn't blocked as a whole. Counts are kept in memory (single instance); production would use Redis or an API gateway.

Main endpoints: `POST /api/auth/login` · `GET /api/auth/me` · `GET /api/policies/mine` · `POST /api/claims` · `GET /api/claims/mine` · `GET /api/claims/{id}` · `POST /api/claims/{id}/respond` · `GET /api/claims?status=&type=&assignedToMe=` · `POST /api/claims/{id}/assign` · `/request-info` · `/reserve` · `/settle` · `/reject` · `GET /api/dashboard/workload` · `GET /api/dashboard/exposure` · `GET /api/notifications/mine` · `POST /api/notifications/mine/read`

**Async across both tiers:** REST calls return straight away with the current status. The database is the source of truth for status, and Kafka only drives notifications. Angular reloads claim data after each action and polls `GET /notifications/mine`.

## 6. What a claims officer needs to see

- **Queue:** unassigned claims, oldest first, with claim age in days, type, estimated amount, and filters for status and type.
- **My claims:** what is assigned to me, with "waiting on claimant" clearly marked.
- **Review page:** claim details, the claimant's estimate next to the current reserve, policy (coverage limit, dates), info request history, timeline, and only the actions allowed for the current status.
- **Team dashboard:** for each officer, open claims by status, claims decided in the last 30 days, and average days from submission to decision.

## 7. Outstanding liability exposure

Outstanding claim = status is `Submitted`, `UnderReview` or `InfoRequested`.

Exposure per claim = its **reserve**, the amount the insurer expects to pay.

- At submit, the reserve starts at **min(EstimatedAmount, Policy.CoverageLimit)**, so a new claim counts in exposure straight away, and we never reserve more than the policy covers.
- The claimant's estimate is only a starting point. After assessing the claim, the assigned officer adjusts the reserve, because that is the number the business relies on.
- Total exposure = the sum of reserves on outstanding claims.

The dashboard shows total exposure **per currency** (amounts in different currencies are never added together), broken down by status and by type. Settling or rejecting a claim removes it from exposure straight away.

## 8. What we leave out, and why

| Left out | Why / what would replace it |
|---|---|
| Document and photo uploads | Needs blob storage; description and location are enough to show the flow |
| Payments, partial settlements, reopening claims | Outside the core flow |
| Excess (deductible) | It would lower the reserve and the settlement; left out to keep the amount rules simple |
| Reserve change history | Only the current reserve is stored; an audit table would record each change |
| Transactional outbox | Documented gap (section 4) |
| Real-time push (SignalR / WebSockets) | Polling is enough for a demo |
| Email / SMS | Notifications are in-app only |
| Sign-up, SSO, manager role | Users are seeded; officers see the team dashboard |
| Microservices, Kubernetes, public hosting | One service is enough at this size; runs locally with Docker Compose |
