# AI Working Journal

Start: 1 Dec 2026, 11:00pm
Breaks: none
End: 2 Dec 2026, 2:32am
Total: 3h 32m

Before starting: wrote down my requirements, discussed the domain with AI, and planned the
build steps and prompts with AI (plan kept outside the repo). Installed tools
and pulled Docker images. A first AI chat (10:42pm) was discarded because it
skipped the design step; its code was deleted and I restarted at 11:00pm.

Process: I used a second AI chat as a reviewer to check each step's output
before committing. Some of my challenges came from that review.

Note: entries for P and B1 were written later, during B3; times match the commits.

## 23:10 · P Plan
**Asked:** AI to write DESIGN.md covering 7 design questions I set myself, with Mermaid
diagrams, and to give me options where there was a real choice.
**AI suggested:** one API with in-process Kafka consumer; exposure =
min(estimate, coverage limit) by currency; plain User table; polling; no manager role.
**Challenged:** Asked what a reserve is and why it was not used for exposure.
AI admitted its default was a time cut and weaker on domain understanding,
because it trusts the claimant's own estimate.
**Accepted:** D1, D3–D6 (option A) and both status rules: they fit the scope
and time limit, and I can explain each one.
**Overrode:** Rejected AI's original exposure default (A). After my question,
AI proposed C and I chose it: reserve starts at min(estimate, limit), the
officer adjusts it, exposure = open reserves by currency. Excess left out.

## 23:18 · B1 Empty projects
**Asked:** AI to create the solution, test project, Postgres compose, Swagger
and GET /health.
**AI suggested:** Swashbuckle for Swagger UI; pinned packages to 10.x after the
11.x versions failed to restore on .NET 10; a /health integration test now so
the test setup is ready for B7.
**Accepted:** All of it, after running the check myself: 1 test passes,
/health returns Healthy, Swagger opens.

## 23:24 · B2 Model
**Asked:** AI to create the enums and entities from DESIGN.md and explain each entity in one line and how they relate. Also told AI to append each step's journal entry to this file, keeping my actions separate from its reasoning.
**Accepted:** All of it; build passes with 0 errors.
**AI suggested:** Leave Notification and ProcessedEvent until K3, as in my plan. Use Guid ids so claim URLs can't be guessed, decimal for money, DateOnly for incident and policy dates, and a nullable AssignedOfficerId because a new claim has no officer. Keep business rules out of the entities so they all live in ClaimService (B6). Name the enum InsuranceType so Policy.Type and Claim.Type share it. Flagged that `Claim` clashes with `System.Security.Claims.Claim`, to handle in B4.

## 23:31 · B3 Database
**Asked:** Nothing new. After I said B2 was done, AI moved on to B3 from my plan: DbContext, seed demo users and policies, and the first migration.
**Accepted:** All of it after checking: tables and 4 demo users created, xmin in the migration, 1 test passes.
**Challenged:** (23:33) Before committing, I asked what stops two officers from both assigning the same claim at the same moment. AI's B3 had no protection, only a plan to check "unassigned" in the service, which can still race. I had it add a concurrency token on Claim (Postgres xmin) and regenerate the migration.
**AI suggested:** Set enums-as-strings and decimal(18,2) once in ConfigureConventions instead of on each property. Use Restrict on foreign keys to users and policies so deleting one can't wipe claims; only a claim's own InfoRequests and StatusChanges cascade. Add unique indexes on Email, PolicyNumber and ClaimNumber, plus indexes for the officer queue (Status, SubmittedAt) and workload (AssignedOfficerId, Status). Seed in code (DbSeeder) instead of EF HasData, because password hashes are salted and would change every migration. Make policy dates relative to the seed date so they never expire before review. Seed 2 claimants (for the "can't see other claims" test) and 2 officers (for team workload). Migrate and seed on startup.
**Known gap:** the /health test now needs the local Postgres running, because startup migrates the DB. It moves to Testcontainers in B7.

## 23:43 · B4 Middleware + Login
**Asked:** AI to go on to the next step from my plan (B4: pipeline, JWT login with TokenService and AuthController, and a token test).
**Accepted:** All of it after checking myself: login, /me, 401 on wrong password, 429 on the 6th try, 7 tests pass.
**Challenged:** (23:45) Before committing, I pointed out that login had no rate limit and proposed 5 tries a minute per email + IP. AI's B4 had no brute-force protection.
**Decided:** AI explained the built-in .NET rate limiter can only key on IP (it runs before the body is read) and gave two options. I chose A, a failed-attempt counter per email + IP in AuthController, over B, the built-in per-IP limiter: an office sharing one IP shouldn't share 5 tries, and an attacker elsewhere can't lock out a real user. Only failures count; a success clears the count; while blocked, even the right password gets 429. Added to DESIGN.md with its limit (in-memory, single instance; production would use Redis or an API gateway).
**AI suggested:** Pipeline order: exception handler first (catches errors from everything after it), then Swagger, CORS (must answer the browser's preflight before auth rejects it), authentication (who are you), authorization (are you allowed). Token claims are sub = user id, role, name and email, with MapInboundClaims off so the claim names stay as written. One generic "Invalid email or password." message, so a login attempt can't tell whether an email exists. Emails compared in lowercase. GetUserId() helper so controllers always take the user id from the token, never from the request body. Signing key only in appsettings.Development.json (dev-only); production would use a secret manager. Bearer button in Swagger. Login DTOs live in Auth now; claim DTOs come in B5.
**Tests:** TokenServiceTests checks the token has the user id, role and issuer, and the expiry time. LoginAttemptLimiterTests (23:49): blocks after 5 failures, another IP isn't blocked, success resets, unblocks after 1 minute (uses a fake clock). 7 tests pass. Manual check: 5 wrong passwords give 401, the 6th gives 429, the right password while blocked gives 429, another user on the same IP gives 200.

## 23:55 · B5 JSON contract
**Asked:** AI to create the claim request and response DTOs with validation, explain why DTOs are separate from entities, and show how to check that bad input returns 400.
**Accepted:** All of it after checking: 12 tests pass; bad login input returns 400 with field errors.
**AI suggested:** Request DTOs are classes with validation attributes (required fields, lengths, amount > 0). Required ids, dates and amounts are nullable (Guid?, decimal?) so a missing field fails [Required] instead of silently becoming 0 or an empty Guid. The DTO checks shape only; rules that need data or time (policy is the claimant's and active, incident date inside the policy period and not in the future, settle ≤ coverage limit) go in ClaimService (B6). No Type field on submit, because the type is copied from the policy. ReserveAmount is null for claimants: the reserve is internal, so only officers see it. AllowedActions on the claim detail is filled by the service, so Angular doesn't repeat the status rules. Enums go out as strings ("UnderReview"). Flagged a gap: the report form needs the claimant's policies, so GET /api/policies/mine should be added in B7 (not in DESIGN.md yet).
**Tests:** ClaimRequestValidationTests, 5 tests (valid submit passes; missing policy, zero estimate, zero settle amount and empty reject reason all fail). 12 tests pass. The 400 can't be shown in Swagger for claims yet, because there is no claim endpoint until B7; login already shows the same mechanism.

## 00:05 · B6 Service
**Asked:** AI to create ClaimService with the status and reserve rules from DESIGN.md, turn rule violations and DbUpdateConcurrencyException into 409, write xUnit tests (plain Assert) for every allowed and blocked transition, and add the concurrency test promised in B3 (two officers assign the same claim at once; the second fails).
**Accepted:** All of it after checking: 73 tests pass, including the two-officer race test.
**AI suggested:** Split the rules in two. ClaimWorkflow is a pure table of which action is allowed from which status, so all 30 action × status combinations are tested without a database. ClaimService loads the claim, checks status first, then that the caller is the assigned officer, then the amounts, then saves. Errors: rule violation → 409, concurrency conflict → 409 ("changed by someone else, reload"), not the assigned officer → 403, claim or policy not found (including another claimant's) → 404. Every status change writes a timeline row. Submit also checks the policy is the claimant's own, the incident date isn't in the future, and it's within the policy period. Claim numbers look like CLM-20261202-7F3A9C (date + random, protected by the unique index) instead of a DB sequence, to avoid an extra migration. Service tests run against a real Postgres in Testcontainers, because the xmin race only happens on real Postgres. The race test loads the claim in two contexts before either saves, which is how two simultaneous requests look.
**Decided:** I had asked for rule violations to be 409. AI made "not the assigned officer" 403 instead. I kept 403: it's about who is acting (permission), not the claim's status (conflict).
**Tests:** ClaimWorkflowTests (30 transition cases + 6 allowed-action cases), ClaimServiceTests (20 against Postgres, including Settle on Rejected → blocked and the two-officer race), ApiExceptionHandlerTests (5: rule violation → 409, concurrency → 409, not found → 404, forbidden → 403, unknown errors left for the default 500). 73 tests pass.

## 00:09 · B7 API Claimant
**Asked:** AI to go on to B7 from my plan: claimant endpoints (submit, my claims, claim detail, respond) and an integration test with WebApplicationFactory + Testcontainers proving a claimant can't see another claimant's claim.
**Accepted:** All of it after checking in Swagger: login, my policies, submit a claim, see it in my claims; tests pass.
**AI suggested:** Added GET /api/policies/mine (the gap flagged in B5) and listed it in DESIGN.md. Reads live in ClaimQueries, and the changes stay in ClaimService. Role checks use [Authorize(Roles = nameof(UserRole.Claimant))]. The user id always comes from the token. Another claimant's claim returns 404, not 403, so you can't even tell it exists. Submit returns 201 with a Location header and the full claim detail, so the screen can show the claim number straight away. Claimants never get the reserve (null); officers do. Fixed the B3 known gap: the API tests now start their own Postgres container, so `dotnet test` doesn't need the local DB. Checked by stopping the local DB during the test run.
**Tests:** ClaimantEndpointsTests (9): another claimant's claim gives 404 on detail and respond, and it's missing from my list; submit returns 201 + claim number + no reserve; my claims lists the new claim; bad input returns 400 naming PolicyId, EstimatedAmount and Description (the B5 promise); another claimant's policy gives 404; policies/mine returns only my 2 policies; officer submitting gives 403; no token gives 401; officer sees the reserve and the Assign action. 82 tests pass.

## 00:16 · B8 API Officer
**Asked:** AI to create the officer-only endpoints (queue with status / type / assigned-to-me filters, assign to me, request info, set reserve, settle, reject) and one WebApplicationFactory + Testcontainers test for the full flow: submit → assign → request info → respond → set reserve → settle.
**Accepted:** All of it after running the tests: 83 pass, including the full flow over real HTTP. The full flow will be checked by hand in the Angular app.
**AI suggested:** A separate ClaimReviewController with [Authorize(Roles = Officer)] on the whole class, so no officer action can be left unprotected by mistake. It shares the api/claims route with the claimant controller. Every action returns the updated claim detail, so the screen refreshes from one response. The queue is oldest first, because the claim waiting longest should be picked up first. Filters are optional and combine. The queue shows the reserve, because officers need it. Renamed the filter in DESIGN.md from `assigned` to `assignedToMe` to match the code.
**Tests:** One full-flow test (OfficerFlowTests) over real HTTP. It also checks: the claim appears in the filtered queue; settling while info is requested gives 409; the claimant sees the question and only a Respond action; the timeline is Submitted → UnderReview → InfoRequested → UnderReview → Settled; the claimant still never sees the reserve; a claimant calling the queue gets 403. 83 tests pass.

## 00:20 · B9 Dashboard
**Asked:** AI to do B9 and B10 one after another: build, run all tests, commit with my plan's message, append the journal, don't push, and stop if a test fails or a real decision is needed. I batched these to use the time better, now that the core rules and tests were in place, and reviewed them together.
**Accepted:** All of it after review: 88 tests pass. The dashboard numbers will be checked by hand in the Angular app.
**AI suggested:** Two officer-only endpoints. GET /api/dashboard/exposure gives the sum of reserves on outstanding claims (Submitted, UnderReview, InfoRequested) per currency, broken down by status and by type; currencies are never added together. GET /api/dashboard/workload gives, for each officer, UnderReview and InfoRequested counts, claims decided in the last 30 days and the average days from submission to decision, plus the number of unassigned claims. Officers with no claims still show, with zeros. The maths is in a pure DashboardCalculator, so it's tested without a database. The database only selects the needed columns. Trade-off: the grouping happens in memory; at large scale it would move into SQL GROUP BY.
**Tests:** DashboardCalculatorTests (5): exposure per currency excludes Settled and Rejected; breakdown by status and type; settling removes the claim from exposure; no outstanding claims means no exposure; workload counts, the 30-day window, average days, an officer with no claims, unassigned count. 88 tests pass. Manual check: both endpoints return 200 against the local Postgres (run on port 5081, because 5080 was in use by my own run).

## 00:23 · B10 Docker API
**Asked:** (Same instruction as B9: continue without stopping, commit, don't push.)
**Accepted:** All of it after checking myself: docker compose up from empty volumes, /health is Healthy, Swagger opens.
**AI suggested:** A multi-stage Dockerfile: the SDK image builds, the small aspnet image runs. The .csproj is copied and restored first, so package downloads are cached when only code changes. A .dockerignore keeps bin/obj, tests, .git and PDFs out of the image. In compose, the api waits for the db healthcheck, then migrates and seeds on startup (already in Program.cs), and is reachable at localhost:5080. The container runs as Development so Swagger and the dev-only JWT key are available for the local demo; the connection string is overridden to point at the db container. Found and fixed during the fresh-start test: Npgsql logged a missing Kerberos library error in the slim image, so I set `Gss Encryption Mode=Disable` (Kerberos isn't used). One harmless log remains on the very first start: EF tries to read its history table before creating it.
**Tests:** 88 pass. Fresh start checked with a separate compose project and new empty volumes (ports changed, because my own run held 5080): health is Healthy, Swagger gives 200, login works, seeded policies are returned. Then removed it with `down -v`. My normal DB data was not touched.

## 01:00 · K1 Kafka in compose
**Asked:** AI to do K1–K4 and A1–A7 one after another: build, run all tests (dotnet test, and ng test once Angular exists), commit with my plan's messages, append the journal, don't push, and stop only if a test fails or a real decision is needed. Angular design: Apple-like, Inter, navy #0B1F3A, white cards on light grey, status as dot + word, no slogans or branding; claimants land on Report a claim / My claims, officers on the queue.
**Accepted:** All of it after review: tests pass, and the full stack was checked in the browser (claimant → officer flow, notifications).
**AI suggested:** A single Kafka 4.3.1 node in KRaft mode (no Zookeeper), pinned to a version instead of `latest`. Two listeners: kafka:9092 for containers, localhost:9094 for the API when run with `dotnet run`. Auto topic creation is off. A one-shot `kafka-init` container creates `claims.events` (3 partitions) with `--if-not-exists`, so it's safe to run again. The api waits until kafka-init finishes. Three partitions because events are keyed by ClaimId: events for one claim stay in order, and different claims can be processed in parallel.
**Tests:** 88 pass (no code change). Manual check: `kafka-topics.sh --list` shows claims.events with 3 partitions; re-running kafka-init exits 0.

## 01:04 · K2 Producer
**Asked:** (Same run as K1.)
**Accepted:** All of it after review: tests pass, and the full stack was checked in the browser (claimant → officer flow, notifications).
**AI suggested:** IEventPublisher with a KafkaEventPublisher (Confluent.Kafka). ClaimService publishes ClaimSubmitted, ClaimAssigned, InfoRequested, InfoProvided, ClaimSettled or ClaimRejected after SaveChanges; setting the reserve publishes nothing, because nobody needs to be told. Each event has EventId, Type, ClaimId, ClaimNumber, ClaimantId, OfficerId and OccurredAt, as JSON with the ClaimId as the message key, so one claim's events stay in order. Save first, then publish: the database is the truth, and we never announce something that didn't save. What can go wrong: the app crashes, or Kafka is down, between the save and the publish, and the event is lost. The publisher logs the error and doesn't fail the request (the claim is saved). A transactional outbox would fix this: write the event to an Outbox table in the same transaction, and a background job publishes it. That's left out for time and documented. Producer settings: acks=all, idempotence on, and a 5-second timeout so a Kafka outage doesn't hang requests. API tests replace the Kafka publisher with a fake, so tests don't need Kafka.
**Tests:** 4 new (each action publishes the right event, with claim, claimant and officer ids and unique EventIds; reject publishes ClaimRejected; a blocked action publishes nothing; an event survives a JSON round trip). 92 tests pass. Manual check: submitted and assigned a claim against the real API; kafka-console-consumer showed ClaimSubmitted and ClaimAssigned with the ClaimId as key.
**Watch events:** `docker compose exec kafka /opt/kafka/bin/kafka-console-consumer.sh --bootstrap-server localhost:9092 --topic claims.events --from-beginning --property print.key=true`

## 01:07 · K3 Consumer
**Asked:** (Same run as K1.)
**Accepted:** All of it after review: tests pass, and the full stack was checked in the browser (claimant → officer flow, notifications).
**AI suggested:** A BackgroundService (ClaimEventsConsumer) reads claims.events and passes each event to ClaimEventHandler. The handler is a separate class, so it's tested without Kafka. Recipients: ClaimSubmitted → every officer; InfoProvided → the assigned officer; Assigned, InfoRequested, Settled and Rejected → the claimant. A Notification table (new migration AddNotifications) is cascade-deleted with its claim. The consumer commits the offset only after handling the event. If handling fails, it logs and moves on (no retry or dead-letter topic, for time). GET /api/notifications/mine returns the latest 50, and POST /api/notifications/mine/read marks them read; I added it so Angular can show an unread count (also in DESIGN.md). The consumer can be switched off with Kafka:ConsumerEnabled. API tests switch it off and use an in-process publisher that calls the same handler, so notifications are tested end to end without Kafka.
**Tests:** ClaimEventHandlerTests (6, real Postgres): submitted notifies both officers; info requested, assigned, settled and rejected notify the claimant; info provided notifies the assigned officer. NotificationEndpointsTests (1): an officer sees the new-claim notification and marks it read; the claimant doesn't get it. 99 tests pass. Manual check against real Kafka: submitted a claim, and the officer's notification appeared within 1 second.

## 02:15 · K4 Safe to repeat
**Asked:** (Same run as K1.)
**Accepted:** All of it after review: tests pass, and the full stack was checked in the browser (claimant → officer flow, notifications).
**AI suggested:** Kafka guarantees "at least once" delivery: after a crash or rebalance, an event can come again. The handler now records each EventId in a ProcessedEvents table (EventId is the primary key, new migration AddProcessedEvents). It skips an event it has already seen. The notifications and the ProcessedEvent row are saved in one SaveChanges, so both happen or neither. If two copies arrive at the same moment, the primary key rejects the second insert and the handler treats it as already done. Same idea as ClientId in SafeShift.
**Tests:** 3 new handler tests (real Postgres): the same event twice gives 1 notification and the second call returns "skipped"; three copies handled at the same time give one set of notifications; two different events for one claim are both handled. 102 tests pass.

## 02:22 · A1 Angular app + design
**Asked:** (Same run as K1.)
**Accepted:** All of it after review: tests pass, and the full stack was checked in the browser (claimant → officer flow, notifications).
**AI suggested:** Angular 22 (standalone components, zoneless, signals, Vitest) in web/. Design tokens in styles.scss: navy #0b1f3a, white cards on #f4f5f7, soft shadow, 16px radius, pill buttons, and colours reserved for statuses. The Inter font is installed from npm (@fontsource-variable/inter) instead of Google Fonts, so the app makes no external calls. A sticky, slightly translucent top bar with a plain "Claims" wordmark (no company name). API base URL in one file (api-url.ts).
**Tests:** ng test: 1 passed (the shell renders). ng build succeeds. dotnet test not re-run: no backend change since K4 (102 passed).

## 02:24 · A2 Login + auth
**Asked:** (Same run as K1.)
**Accepted:** All of it after review: tests pass, and the full stack was checked in the browser (claimant → officer flow, notifications).
**AI suggested:** AuthService keeps the session (token, expiry, user) in a signal and in localStorage, so a page refresh keeps you signed in. An expired token is ignored on load. Trade-off: localStorage can be read by injected scripts (XSS); an httpOnly cookie is safer but needs CSRF handling, which is left out for time. A functional HTTP interceptor adds `Authorization: Bearer` only to calls to our API (never to other sites). On a 401 it signs out and goes to /login. roleGuard('Claimant' | 'Officer') sends signed-out visitors to /login and the wrong role to their own home: claimants → /claims, officers → /queue. The login page shows the API's own message (e.g. "Invalid email or password.", or the 429 rate-limit message). The top bar shows role-based navigation, the user's name and Sign out. The Claims and Queue pages are placeholders, filled in A3 and A5.
**Tests:** guards.spec.ts (5): officer allowed, claimant allowed, claimant sent to /claims, officer sent to /queue, signed out sent to /login. ng test: 6 passed. ng build succeeds.

## 02:26 · A3 Claimant: report + list
**Asked:** (Same run as K1.)
**Accepted:** All of it after review: tests pass, and the full stack was checked in the browser (claimant → officer flow, notifications).
**AI suggested:** models.ts mirrors the backend DTOs as TypeScript interfaces (the backend owns the contract). ClaimsApi is the one place that knows the URLs. "My claims" is a table with claim number, policy, type, incident date, estimate and status; clicking a row opens the claim. Both pages offer "Report a claim". The report form has: policy (only the claimant's own, from /policies/mine), incident date (can't be after today), location, what happened, and estimated amount, labelled with the selected policy's currency. There's no "type" field, because the type comes from the policy. After submitting, the page shows the claim number and status with "View claim" and "My claims" buttons. API errors are shown as one readable line (problemMessage turns 400 field errors or 409 titles into text). Status is shown as a coloured dot plus a word (StatusBadge), never colour alone.
**Tests:** ng test: 6 passed (no new test in this step). ng build succeeds. Browser flow checked at the end of the run.

## 02:27 · A4 Claimant: detail
**Asked:** (Same run as K1.)
**Accepted:** All of it after review: tests pass, and the full stack was checked in the browser (claimant → officer flow, notifications).
**AI suggested:** The claim detail page shows facts, questions and answers, and a status timeline. When the backend's allowedActions includes Respond, a highlighted card shows the officer's open question with a response form; after sending, the page shows the returned claim (status back to Under review). The frontend never decides the rules itself; it only reads allowedActions. Shared pieces (ClaimFacts, ClaimTimeline, InfoRequests) will be reused on the officer's review page. Notifications: the top bar shows an unread count, refreshed every 30 seconds while signed in (polling, as decided in DESIGN.md). The Notifications page lists them, links each one to its claim (claimants → /claims/:id, officers → /queue/:id) and marks them read on open.
**Tests:** status.spec.ts (6): a label for each of the 5 statuses, and StatusBadge renders a dot plus the word (not colour alone). ng test: 12 passed. ng build succeeds.

## 02:29 · A5 Officer: queue + review
**Asked:** (Same run as K1.)
**Accepted:** All of it after review: tests pass, and the full stack was checked in the browser (claimant → officer flow, notifications).
**AI suggested:** The queue lists claims oldest first, with filters for status, type and "Assigned to me" that match the API's query parameters. Each row shows the claim number, claimant, type, age in days, reserve, handler and status. An "Assign to me" button appears on Submitted claims; if another officer got there first, the API's 409 message is shown and the list reloads. The review page reuses the claimant's facts, questions and timeline, with an actions panel: Assign, Save reserve, Request information, Settle (amount pre-filled with the reserve) and Reject (reason). Each action is only enabled when the backend's allowedActions includes it, so the screen can't offer an action the API would refuse. Rule errors (e.g. amount above the coverage limit) show the API's message.
**Tests:** ng test: 12 passed (no new test in this step). ng build succeeds.

## 02:30 · Stop building
**Decided:** I stopped building after A5 to finish within my time limit, and moved straight to the README and this journal. Following the cut order in my plan, the Angular dashboard (A6) and serving Angular from nginx in compose (A7) were left out. The dashboard data is available through Swagger.

## Closing summary

**Main decisions**
1. Backend first, as I planned: one service (modular monolith) with the Kafka consumer in the same process.
2. REST for anything the user waits for (submit returns the claim number immediately; officer actions). Kafka for what happens after (notifications). Save to the database first, then publish.
3. All status rules in one place (ClaimWorkflow + ClaimService). The API sends allowedActions, so Angular only shows what the backend allows.
4. Exposure = sum of reserves on open claims, per currency. The reserve starts at min(estimate, coverage limit) and the officer adjusts it.
5. Tests against a real PostgreSQL (Testcontainers) instead of an in-memory database, because the concurrency rule only exists in real Postgres.

**Where I challenged or overrode the AI**
- P: AI's exposure default trusted the claimant's own estimate. I questioned it and chose reserves (option C).
- B3: AI's design had no protection against two officers assigning the same claim. I had it add a concurrency token (xmin), with a test.
- B4: Login had no brute-force protection. I proposed 5 tries a minute per email + IP and chose that over the built-in per-IP limiter.
- B6: I asked for all rule violations to be 409; AI made "not the assigned officer" 403. I kept 403 because it's a permission problem, not a status conflict.
- Process: I discarded a first AI session that skipped the design step, and used a second AI chat to review each step before committing.

**What I would build next with more time**
1. The Angular dashboard screen (exposure per currency, workload per officer), then serve Angular from nginx in compose.
2. A transactional outbox, so no event is lost if the app stops between saving and publishing; then retry and a dead-letter topic for failed events.
3. Reserve change history and the excess (deductible) in the amount rules.
4. Document and photo uploads on claims.
5. Real-time updates (SignalR) instead of polling, and a CI pipeline that runs both test suites on every push.