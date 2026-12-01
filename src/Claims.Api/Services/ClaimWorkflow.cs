using Claims.Api.Domain;

namespace Claims.Api.Services;

public static class ClaimWorkflow
{
    private static readonly Dictionary<ClaimAction, ClaimStatus[]> AllowedFromStatuses = new()
    {
        [ClaimAction.Assign] = [ClaimStatus.Submitted],
        [ClaimAction.RequestInfo] = [ClaimStatus.UnderReview],
        [ClaimAction.Respond] = [ClaimStatus.InfoRequested],
        [ClaimAction.SetReserve] = [ClaimStatus.UnderReview, ClaimStatus.InfoRequested],
        [ClaimAction.Settle] = [ClaimStatus.UnderReview],
        [ClaimAction.Reject] = [ClaimStatus.UnderReview, ClaimStatus.InfoRequested]
    };

    private static readonly ClaimAction[] AssignedOfficerActions =
        [ClaimAction.RequestInfo, ClaimAction.SetReserve, ClaimAction.Settle, ClaimAction.Reject];

    public static bool IsAllowed(ClaimAction action, ClaimStatus status) =>
        AllowedFromStatuses[action].Contains(status);

    public static IReadOnlyList<ClaimAction> AllowedActions(Claim claim, Guid userId, UserRole role)
    {
        if (role == UserRole.Claimant)
        {
            return claim.ClaimantId == userId && IsAllowed(ClaimAction.Respond, claim.Status)
                ? [ClaimAction.Respond]
                : [];
        }

        if (claim.AssignedOfficerId is null)
        {
            return IsAllowed(ClaimAction.Assign, claim.Status) ? [ClaimAction.Assign] : [];
        }

        if (claim.AssignedOfficerId != userId)
        {
            return [];
        }

        return AssignedOfficerActions.Where(action => IsAllowed(action, claim.Status)).ToList();
    }
}
