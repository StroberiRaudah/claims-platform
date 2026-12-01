using Claims.Api.Domain;
using Claims.Api.Services;

namespace Claims.Api.Tests;

public class ClaimWorkflowTests
{
    private static readonly Guid ClaimantId = Guid.NewGuid();
    private static readonly Guid OfficerId = Guid.NewGuid();
    private static readonly Guid OtherOfficerId = Guid.NewGuid();

    public static TheoryData<ClaimAction, ClaimStatus, bool> EveryActionFromEveryStatus()
    {
        var allowedInDesign = new Dictionary<ClaimAction, ClaimStatus[]>
        {
            [ClaimAction.Assign] = [ClaimStatus.Submitted],
            [ClaimAction.RequestInfo] = [ClaimStatus.UnderReview],
            [ClaimAction.Respond] = [ClaimStatus.InfoRequested],
            [ClaimAction.SetReserve] = [ClaimStatus.UnderReview, ClaimStatus.InfoRequested],
            [ClaimAction.Settle] = [ClaimStatus.UnderReview],
            [ClaimAction.Reject] = [ClaimStatus.UnderReview, ClaimStatus.InfoRequested]
        };

        var data = new TheoryData<ClaimAction, ClaimStatus, bool>();
        foreach (var action in Enum.GetValues<ClaimAction>())
        {
            foreach (var status in Enum.GetValues<ClaimStatus>())
            {
                data.Add(action, status, allowedInDesign[action].Contains(status));
            }
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(EveryActionFromEveryStatus))]
    public void Action_is_allowed_only_from_the_statuses_in_the_design(ClaimAction action, ClaimStatus status, bool expectedAllowed)
    {
        Assert.Equal(expectedAllowed, ClaimWorkflow.IsAllowed(action, status));
    }

    [Fact]
    public void Any_officer_can_assign_an_unassigned_submitted_claim()
    {
        var claim = NewClaim(ClaimStatus.Submitted, assignedOfficerId: null);

        Assert.Equal([ClaimAction.Assign], ClaimWorkflow.AllowedActions(claim, OfficerId, UserRole.Officer));
    }

    [Fact]
    public void Assigned_officer_can_review_a_claim_under_review()
    {
        var claim = NewClaim(ClaimStatus.UnderReview, OfficerId);

        Assert.Equal(
            [ClaimAction.RequestInfo, ClaimAction.SetReserve, ClaimAction.Settle, ClaimAction.Reject],
            ClaimWorkflow.AllowedActions(claim, OfficerId, UserRole.Officer));
    }

    [Fact]
    public void Other_officer_has_no_actions_on_an_assigned_claim()
    {
        var claim = NewClaim(ClaimStatus.UnderReview, OfficerId);

        Assert.Empty(ClaimWorkflow.AllowedActions(claim, OtherOfficerId, UserRole.Officer));
    }

    [Fact]
    public void Claimant_can_only_respond_when_info_is_requested()
    {
        Assert.Equal(
            [ClaimAction.Respond],
            ClaimWorkflow.AllowedActions(NewClaim(ClaimStatus.InfoRequested, OfficerId), ClaimantId, UserRole.Claimant));
        Assert.Empty(ClaimWorkflow.AllowedActions(NewClaim(ClaimStatus.UnderReview, OfficerId), ClaimantId, UserRole.Claimant));
    }

    [Fact]
    public void Another_claimant_cannot_respond()
    {
        var claim = NewClaim(ClaimStatus.InfoRequested, OfficerId);

        Assert.Empty(ClaimWorkflow.AllowedActions(claim, Guid.NewGuid(), UserRole.Claimant));
    }

    [Fact]
    public void Settled_and_rejected_claims_have_no_actions()
    {
        Assert.Empty(ClaimWorkflow.AllowedActions(NewClaim(ClaimStatus.Settled, OfficerId), OfficerId, UserRole.Officer));
        Assert.Empty(ClaimWorkflow.AllowedActions(NewClaim(ClaimStatus.Rejected, OfficerId), OfficerId, UserRole.Officer));
    }

    private static Claim NewClaim(ClaimStatus status, Guid? assignedOfficerId) => new()
    {
        Id = Guid.NewGuid(),
        ClaimantId = ClaimantId,
        AssignedOfficerId = assignedOfficerId,
        Status = status
    };
}
