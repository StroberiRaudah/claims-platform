# AI Working Journal

Start:11:00pm 1 dec
Breaks:-
End:01:00am 2 dec
Total:2hrs

Before starting: read the brief, discussed the domain and requirements with AI, installed tools and pulled Docker images.

<!-- Copy this block for each step:

## HH:MM · Step
**Asked:**
**Accepted:**
**Challenged:**
**Overrode:**

-->

## 23:24 · B2 Model
**Asked:** AI to create the enums and entities from DESIGN.md and explain each entity in one line and how they relate. Also told AI to append each step's journal entry to this file, keeping my actions separate from its reasoning.
**Accepted:** <fill in after review>
**AI suggested:** Leave Notification and ProcessedEvent until K3, as in my plan. Use Guid ids so claim URLs can't be guessed, decimal for money, DateOnly for incident and policy dates, and a nullable AssignedOfficerId because a new claim has no officer. Keep business rules out of the entities so they all live in ClaimService (B6). Name the enum InsuranceType so Policy.Type and Claim.Type share it. Flagged that `Claim` clashes with `System.Security.Claims.Claim`, to handle in B4.
