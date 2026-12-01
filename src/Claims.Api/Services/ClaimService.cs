using Claims.Api.Contracts;
using Claims.Api.Data;
using Claims.Api.Domain;
using Claims.Api.Events;
using Microsoft.EntityFrameworkCore;

namespace Claims.Api.Services;

public class ClaimService(ClaimsDbContext db, TimeProvider clock, IEventPublisher eventPublisher)
{
    public async Task<Claim> SubmitAsync(Guid claimantId, SubmitClaimRequest request)
    {
        var policy = await db.Policies.SingleOrDefaultAsync(p => p.Id == request.PolicyId && p.HolderId == claimantId)
            ?? throw new ClaimNotFoundException("Policy not found.");

        var now = clock.GetUtcNow();
        var incidentDate = request.IncidentDate!.Value;
        var estimatedAmount = request.EstimatedAmount!.Value;

        if (incidentDate > DateOnly.FromDateTime(now.UtcDateTime))
        {
            throw new ClaimRuleViolationException("Incident date cannot be in the future.");
        }

        if (incidentDate < policy.StartDate || incidentDate > policy.EndDate)
        {
            throw new ClaimRuleViolationException("The policy was not active on the incident date.");
        }

        var claim = new Claim
        {
            Id = Guid.NewGuid(),
            ClaimNumber = NewClaimNumber(now),
            PolicyId = policy.Id,
            ClaimantId = claimantId,
            Type = policy.Type,
            IncidentDate = incidentDate,
            Location = request.Location.Trim(),
            Description = request.Description.Trim(),
            EstimatedAmount = estimatedAmount,
            ReserveAmount = Math.Min(estimatedAmount, policy.CoverageLimit),
            Status = ClaimStatus.Submitted,
            SubmittedAt = now,
            UpdatedAt = now
        };

        db.Claims.Add(claim);
        RecordStatusChange(claim.Id, null, ClaimStatus.Submitted, claimantId, null, now);
        await db.SaveChangesAsync();
        await PublishAsync(ClaimEventType.ClaimSubmitted, claim);
        return claim;
    }

    public async Task<Claim> AssignToMeAsync(Guid claimId, Guid officerId)
    {
        var claim = await LoadClaimAsync(claimId);
        EnsureAllowed(ClaimAction.Assign, claim);

        claim.AssignedOfficerId = officerId;
        ChangeStatus(claim, ClaimStatus.UnderReview, officerId, null);
        await db.SaveChangesAsync();
        await PublishAsync(ClaimEventType.ClaimAssigned, claim);
        return claim;
    }

    public async Task<Claim> RequestInfoAsync(Guid claimId, Guid officerId, string question)
    {
        var claim = await LoadClaimAsync(claimId);
        EnsureAllowed(ClaimAction.RequestInfo, claim);
        EnsureAssignedTo(claim, officerId);

        var trimmedQuestion = question.Trim();
        db.InfoRequests.Add(new InfoRequest
        {
            Id = Guid.NewGuid(),
            ClaimId = claim.Id,
            RequestedById = officerId,
            Question = trimmedQuestion,
            RequestedAt = clock.GetUtcNow()
        });
        ChangeStatus(claim, ClaimStatus.InfoRequested, officerId, trimmedQuestion);
        await db.SaveChangesAsync();
        await PublishAsync(ClaimEventType.InfoRequested, claim);
        return claim;
    }

    public async Task<Claim> RespondAsync(Guid claimId, Guid claimantId, string response)
    {
        var claim = await LoadClaimAsync(claimId);
        if (claim.ClaimantId != claimantId)
        {
            throw new ClaimNotFoundException("Claim not found.");
        }

        EnsureAllowed(ClaimAction.Respond, claim);

        var openRequest = await db.InfoRequests
            .Where(r => r.ClaimId == claimId && r.Response == null)
            .OrderByDescending(r => r.RequestedAt)
            .FirstAsync();
        openRequest.Response = response.Trim();
        openRequest.RespondedAt = clock.GetUtcNow();

        ChangeStatus(claim, ClaimStatus.UnderReview, claimantId, null);
        await db.SaveChangesAsync();
        await PublishAsync(ClaimEventType.InfoProvided, claim);
        return claim;
    }

    public async Task<Claim> SetReserveAsync(Guid claimId, Guid officerId, decimal amount)
    {
        var claim = await LoadClaimAsync(claimId);
        EnsureAllowed(ClaimAction.SetReserve, claim);
        EnsureAssignedTo(claim, officerId);
        EnsureWithinCoverage("Reserve", amount, claim.Policy);

        claim.ReserveAmount = amount;
        claim.UpdatedAt = clock.GetUtcNow();
        await db.SaveChangesAsync();
        return claim;
    }

    public async Task<Claim> SettleAsync(Guid claimId, Guid officerId, decimal amount)
    {
        var claim = await LoadClaimAsync(claimId);
        EnsureAllowed(ClaimAction.Settle, claim);
        EnsureAssignedTo(claim, officerId);
        EnsureWithinCoverage("Settled amount", amount, claim.Policy);

        claim.SettledAmount = amount;
        claim.DecidedAt = clock.GetUtcNow();
        ChangeStatus(claim, ClaimStatus.Settled, officerId, $"Settled for {amount:N2} {claim.Policy.Currency}");
        await db.SaveChangesAsync();
        await PublishAsync(ClaimEventType.ClaimSettled, claim);
        return claim;
    }

    public async Task<Claim> RejectAsync(Guid claimId, Guid officerId, string reason)
    {
        var claim = await LoadClaimAsync(claimId);
        EnsureAllowed(ClaimAction.Reject, claim);
        EnsureAssignedTo(claim, officerId);

        claim.RejectionReason = reason.Trim();
        claim.DecidedAt = clock.GetUtcNow();
        ChangeStatus(claim, ClaimStatus.Rejected, officerId, claim.RejectionReason);
        await db.SaveChangesAsync();
        await PublishAsync(ClaimEventType.ClaimRejected, claim);
        return claim;
    }

    private Task PublishAsync(ClaimEventType type, Claim claim) =>
        eventPublisher.PublishAsync(new ClaimEvent(
            Guid.NewGuid(),
            type,
            claim.Id,
            claim.ClaimNumber,
            claim.ClaimantId,
            claim.AssignedOfficerId,
            clock.GetUtcNow()));

    private async Task<Claim> LoadClaimAsync(Guid claimId) =>
        await db.Claims.Include(c => c.Policy).SingleOrDefaultAsync(c => c.Id == claimId)
            ?? throw new ClaimNotFoundException("Claim not found.");

    private static void EnsureAllowed(ClaimAction action, Claim claim)
    {
        if (!ClaimWorkflow.IsAllowed(action, claim.Status))
        {
            throw new ClaimRuleViolationException($"{action} is not allowed when the claim is {claim.Status}.");
        }
    }

    private static void EnsureAssignedTo(Claim claim, Guid officerId)
    {
        if (claim.AssignedOfficerId != officerId)
        {
            throw new ClaimForbiddenException("Only the assigned officer can do this.");
        }
    }

    private static void EnsureWithinCoverage(string amountName, decimal amount, Policy policy)
    {
        if (amount <= 0 || amount > policy.CoverageLimit)
        {
            throw new ClaimRuleViolationException(
                $"{amountName} must be greater than 0 and not above the coverage limit of {policy.CoverageLimit:N2} {policy.Currency}.");
        }
    }

    private void ChangeStatus(Claim claim, ClaimStatus newStatus, Guid actorId, string? note)
    {
        var now = clock.GetUtcNow();
        RecordStatusChange(claim.Id, claim.Status, newStatus, actorId, note, now);
        claim.Status = newStatus;
        claim.UpdatedAt = now;
    }

    private void RecordStatusChange(Guid claimId, ClaimStatus? fromStatus, ClaimStatus toStatus, Guid actorId, string? note, DateTimeOffset changedAt) =>
        db.ClaimStatusChanges.Add(new ClaimStatusChange
        {
            Id = Guid.NewGuid(),
            ClaimId = claimId,
            FromStatus = fromStatus,
            ToStatus = toStatus,
            ActorId = actorId,
            Note = note,
            ChangedAt = changedAt
        });

    private static string NewClaimNumber(DateTimeOffset now) =>
        $"CLM-{now:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}";
}
