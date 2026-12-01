using Claims.Api.Domain;

namespace Claims.Api.Contracts;

public static class ClaimMappings
{
    public static PolicyResponse ToResponse(this Policy policy) => new(
        policy.Id,
        policy.PolicyNumber,
        policy.Type,
        policy.Market,
        policy.Currency,
        policy.CoverageLimit,
        policy.StartDate,
        policy.EndDate);

    public static ClaimSummaryResponse ToSummary(this Claim claim, bool includeReserve) => new(
        claim.Id,
        claim.ClaimNumber,
        claim.Type,
        claim.Status,
        claim.Policy.PolicyNumber,
        claim.Claimant.FullName,
        claim.AssignedOfficer?.FullName,
        claim.IncidentDate,
        claim.EstimatedAmount,
        includeReserve ? claim.ReserveAmount : null,
        claim.Policy.Currency,
        claim.SubmittedAt,
        claim.UpdatedAt);

    public static ClaimDetailResponse ToDetail(this Claim claim, bool includeReserve, IReadOnlyList<string> allowedActions) => new(
        claim.Id,
        claim.ClaimNumber,
        claim.Type,
        claim.Status,
        claim.Policy.ToResponse(),
        claim.Claimant.FullName,
        claim.AssignedOfficer?.FullName,
        claim.IncidentDate,
        claim.Location,
        claim.Description,
        claim.EstimatedAmount,
        includeReserve ? claim.ReserveAmount : null,
        claim.SettledAmount,
        claim.RejectionReason,
        claim.SubmittedAt,
        claim.DecidedAt,
        claim.InfoRequests
            .OrderBy(r => r.RequestedAt)
            .Select(r => new InfoRequestResponse(r.Id, r.Question, r.RequestedBy.FullName, r.RequestedAt, r.Response, r.RespondedAt))
            .ToList(),
        claim.StatusChanges
            .OrderBy(s => s.ChangedAt)
            .Select(s => new StatusChangeResponse(s.FromStatus, s.ToStatus, s.Actor.FullName, s.Note, s.ChangedAt))
            .ToList(),
        allowedActions);
}
