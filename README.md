# Claims Platform

Motor and property claims. Claimants report a claim, track it, answer questions and receive a decision. Claims officers pick up claims, assess them, settle or reject them, and see team workload and outstanding liability exposure.

Design and decisions: [DESIGN.md](DESIGN.md). How AI was used: [AI_JOURNAL.md](AI_JOURNAL.md).

## Prerequisites

- Docker with Docker Compose
- .NET 10 SDK (to run the backend tests)
- Node 22 and npm (to run the Angular app and its tests)

## Run

**1. API, database and Kafka**

```bash
docker compose up -d --build
```

This starts PostgreSQL, a single Kafka node (KRaft), a one-off job that creates the `claims.events` topic, and the API. On startup the API applies migrations and seeds demo users and policies. The first build takes a few minutes.

**2. Angular app**

```bash
cd web
npm ci
npm start
```

| What | URL |
|---|---|
| Web app | http://localhost:4200 |
| API | http://localhost:5080 |
| Swagger UI | http://localhost:5080/swagger |
| Health check | http://localhost:5080/health |

**Run the API outside Docker** (for development): `docker compose up -d db kafka kafka-init`, then `dotnet run --project src/Claims.Api`. Stop the `api` container first, because both use port 5080.

## Demo accounts

All use the password `Demo@123`.

| Email | Name | Role | Policies |
|---|---|---|---|
| claimant@demo.local | Amir Hassan | Claimant | Motor MY (MYR 60,000), Property MY (MYR 400,000) |
| claimant2@demo.local | Tan Mei Ling | Claimant | Motor SG (SGD 50,000) |
| officer@demo.local | Sarah Lim | Officer | — |
| officer2@demo.local | Daniel Wong | Officer | — |

In Swagger: call `POST /api/auth/login`, copy the `token`, click **Authorize** and paste it.

## Tests

```bash
dotnet test                       # 102 tests; needs Docker running (Testcontainers starts its own PostgreSQL)
cd web && npx ng test --watch=false   # 12 Vitest tests
```

| Area | What is tested |
|---|---|
| Status rules | Every action × status combination (30 cases), allowed actions per role |
| ClaimService (real PostgreSQL) | Submit and reserve rules, settle limits, assigned-officer only, two officers assigning the same claim at once (second gets a conflict) |
| API (WebApplicationFactory + PostgreSQL) | A claimant can't see another claimant's claim; full flow submit → assign → request info → respond → set reserve → settle; 400 / 401 / 403 / 404 / 409 |
| Events | Each action publishes the right event; handler creates the right notifications; the same event twice creates one set of notifications |
| Dashboard | Exposure per currency, by status and type; workload per officer |
| Auth | Token contents; login rate limit |
| Angular | Role guards; status label and badge |

Watch Kafka events live:

```bash
docker compose exec kafka /opt/kafka/bin/kafka-console-consumer.sh \
  --bootstrap-server localhost:9092 --topic claims.events --from-beginning --property print.key=true
```

## Key decisions

Full reasoning, diagrams and options in [DESIGN.md](DESIGN.md).

- **One backend service** (modular monolith) with the Kafka consumer in the same process. One team, one database; Kafka still decouples side effects so notifications could move out later.
- **REST for anything the user waits for** (submit returns the claim number straight away; assign, settle, reject). **Kafka for what happens afterwards** (notifications). Save to the database first, then publish.
- **Status rules in one place** (`ClaimWorkflow` + `ClaimService`). The API returns `allowedActions`, so the UI never repeats the rules.
- **Exposure = the reserve on open claims, per currency.** The reserve starts at min(estimate, coverage limit) and the assigned officer adjusts it. Currencies are never added together.
- **Concurrency**: a PostgreSQL `xmin` token on Claim, so two officers can't both assign the same claim (409).
- **Idempotent consumer**: processed event ids are stored, because Kafka can deliver an event more than once.
- **Errors** as ProblemDetails: 400 validation, 401/403 auth, 404 not found (including another claimant's claim), 409 rule or concurrency conflict, 429 too many login attempts.

## What is finished

- Backend: login (JWT, rate-limited), claimant endpoints, officer endpoints (queue with filters, assign, request info, reserve, settle, reject), dashboard endpoints (exposure, workload), notifications.
- Kafka: producer after each status change, consumer that creates notifications, safe to repeat.
- Angular: sign in; claimant "Report a claim", "My claims", claim detail with timeline and responding to questions; officer queue with filters and assign, claim review with all actions; notifications with unread count.
- Docker Compose for the API, database and Kafka.

## What was left out, and why

The brief asks for prioritisation, so the backend came first and the time cap decided the rest.

| Left out | Why / workaround |
|---|---|
| Angular dashboard screen | Time. The data is complete in the API: use Swagger, `GET /api/dashboard/exposure` and `GET /api/dashboard/workload` (officer login). |
| Angular app in Docker (nginx) | Time. Run it with `npm start` as above. |
| Transactional outbox | If the app stops between saving and publishing, that event is lost. An outbox table written in the same transaction would fix this. |
| Retry / dead-letter for failed events | A failed event is logged and skipped. |
| Excess (deductible), reserve history, partial settlements, reopening | Outside the core flow. |
| Document and photo uploads, payments | Needs blob storage and a payment provider. |
| Real-time push (SignalR) | The UI polls notifications every 30 seconds. |
| Email / SMS | Notifications are in-app only. |
| Sign-up, SSO, manager role | Users are seeded; all officers see the team dashboard. |
| httpOnly cookie for the token | The token is kept in localStorage for simplicity; a cookie is safer against XSS but needs CSRF protection. |

## Credentials

All credentials in this repository are **local development defaults**: the PostgreSQL password in `docker-compose.yml`, the JWT signing key in `appsettings.Development.json`, and the demo password. The API container runs in the Development environment so Swagger is available. A production deployment would load secrets from a secret manager and use its own configuration.

## Structure

```
src/Claims.Api/      ASP.NET Core API: Auth, Controllers, Contracts (DTOs), Domain, Data (EF Core), Services, Events (Kafka)
tests/Claims.Api.Tests/  xUnit unit and integration tests
web/                 Angular app
docker-compose.yml   PostgreSQL, Kafka, topic setup, API
```
