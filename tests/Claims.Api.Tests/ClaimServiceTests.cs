using Claims.Api.Contracts;
using Claims.Api.Domain;
using Claims.Api.Events;
using Claims.Api.Services;
using Microsoft.EntityFrameworkCore;

namespace Claims.Api.Tests;

public class ClaimServiceTests(PostgresFixture fixture) : IClassFixture<PostgresFixture>
{
    private const decimal MotorCoverageLimit = 60000m;

    private readonly FakeEventPublisher publisher = new();

    [Fact]
    public async Task Each_action_publishes_its_event_after_saving()
    {
        var claimId = await SubmitAsync(5000m);
        await Run(s => s.AssignToMeAsync(claimId, fixture.OfficerId));
        await Run(s => s.RequestInfoAsync(claimId, fixture.OfficerId, "Please send photos of the damage."));
        await Run(s => s.RespondAsync(claimId, fixture.ClaimantId, "Photos sent by email."));
        await Run(s => s.SetReserveAsync(claimId, fixture.OfficerId, 4500m));
        await Run(s => s.SettleAsync(claimId, fixture.OfficerId, 4500m));

        Assert.Equal(
            [ClaimEventType.ClaimSubmitted, ClaimEventType.ClaimAssigned, ClaimEventType.InfoRequested, ClaimEventType.InfoProvided, ClaimEventType.ClaimSettled],
            publisher.Published.Select(e => e.Type));
        Assert.All(publisher.Published, e => Assert.Equal(claimId, e.ClaimId));
        Assert.All(publisher.Published, e => Assert.Equal(fixture.ClaimantId, e.ClaimantId));
        Assert.Null(publisher.Published[0].OfficerId);
        Assert.All(publisher.Published.Skip(1), e => Assert.Equal(fixture.OfficerId, e.OfficerId));
        Assert.Equal(publisher.Published.Count, publisher.Published.Select(e => e.EventId).Distinct().Count());
    }

    [Fact]
    public async Task Reject_publishes_claim_rejected()
    {
        var claimId = await AssignedClaimAsync();

        await Run(s => s.RejectAsync(claimId, fixture.OfficerId, "Not covered by the policy."));

        Assert.Equal(ClaimEventType.ClaimRejected, publisher.Published[^1].Type);
    }

    [Fact]
    public async Task Blocked_action_publishes_nothing()
    {
        var claimId = await SubmitAsync(5000m);
        var publishedBefore = publisher.Published.Count;

        await Assert.ThrowsAsync<ClaimRuleViolationException>(() =>
            Run(s => s.SettleAsync(claimId, fixture.OfficerId, 1000m)));

        Assert.Equal(publishedBefore, publisher.Published.Count);
    }

    [Fact]
    public void Event_survives_a_json_round_trip()
    {
        var original = new ClaimEvent(Guid.NewGuid(), ClaimEventType.InfoRequested, Guid.NewGuid(), "CLM-20261202-ABC123", Guid.NewGuid(), Guid.NewGuid(), DateTimeOffset.UtcNow);

        var json = original.ToJson();

        Assert.Contains("\"type\":\"InfoRequested\"", json);
        Assert.Equal(original, ClaimEvent.FromJson(json));
    }

    [Fact]
    public async Task Submit_creates_a_submitted_claim_with_reserve_capped_at_coverage_limit()
    {
        var claimId = await SubmitAsync(estimatedAmount: 80000m);

        var claim = await LoadAsync(claimId);
        Assert.Equal(ClaimStatus.Submitted, claim.Status);
        Assert.Equal(InsuranceType.Motor, claim.Type);
        Assert.Equal(80000m, claim.EstimatedAmount);
        Assert.Equal(MotorCoverageLimit, claim.ReserveAmount);
        Assert.StartsWith("CLM-", claim.ClaimNumber);
        var change = Assert.Single(claim.StatusChanges);
        Assert.Null(change.FromStatus);
        Assert.Equal(ClaimStatus.Submitted, change.ToStatus);
    }

    [Fact]
    public async Task Submit_keeps_reserve_equal_to_estimate_below_the_limit()
    {
        var claimId = await SubmitAsync(estimatedAmount: 4200m);

        Assert.Equal(4200m, (await LoadAsync(claimId)).ReserveAmount);
    }

    [Fact]
    public async Task Submit_on_another_claimants_policy_is_not_found()
    {
        await Assert.ThrowsAsync<ClaimNotFoundException>(() =>
            Run(service => service.SubmitAsync(fixture.OtherClaimantId, NewSubmitRequest(5000m))));
    }

    [Fact]
    public async Task Submit_with_incident_before_the_policy_started_is_blocked()
    {
        var request = NewSubmitRequest(5000m, incidentDate: Today().AddYears(-1));

        await Assert.ThrowsAsync<ClaimRuleViolationException>(() =>
            Run(service => service.SubmitAsync(fixture.ClaimantId, request)));
    }

    [Fact]
    public async Task Submit_with_incident_in_the_future_is_blocked()
    {
        var request = NewSubmitRequest(5000m, incidentDate: Today().AddDays(1));

        await Assert.ThrowsAsync<ClaimRuleViolationException>(() =>
            Run(service => service.SubmitAsync(fixture.ClaimantId, request)));
    }

    [Fact]
    public async Task Full_flow_assign_request_info_respond_settle()
    {
        var claimId = await SubmitAsync(5000m);

        Assert.Equal(ClaimStatus.UnderReview, (await Run(s => s.AssignToMeAsync(claimId, fixture.OfficerId))).Status);
        Assert.Equal(ClaimStatus.InfoRequested, (await Run(s => s.RequestInfoAsync(claimId, fixture.OfficerId, "Please upload the police report number."))).Status);
        Assert.Equal(ClaimStatus.UnderReview, (await Run(s => s.RespondAsync(claimId, fixture.ClaimantId, "Report number KL-2026-1188."))).Status);
        Assert.Equal(ClaimStatus.Settled, (await Run(s => s.SettleAsync(claimId, fixture.OfficerId, 4800m))).Status);

        var claim = await LoadAsync(claimId);
        Assert.Equal(fixture.OfficerId, claim.AssignedOfficerId);
        Assert.Equal(4800m, claim.SettledAmount);
        Assert.NotNull(claim.DecidedAt);
        Assert.Equal(5, claim.StatusChanges.Count);
        var infoRequest = Assert.Single(claim.InfoRequests);
        Assert.Equal("Report number KL-2026-1188.", infoRequest.Response);
        Assert.NotNull(infoRequest.RespondedAt);
    }

    [Fact]
    public async Task Reject_from_info_requested_is_allowed()
    {
        var claimId = await AssignedClaimAsync();
        await Run(s => s.RequestInfoAsync(claimId, fixture.OfficerId, "Please send photos of the damage."));

        var claim = await Run(s => s.RejectAsync(claimId, fixture.OfficerId, "No response from claimant."));

        Assert.Equal(ClaimStatus.Rejected, claim.Status);
        Assert.Equal("No response from claimant.", claim.RejectionReason);
    }

    [Fact]
    public async Task Settle_a_rejected_claim_is_blocked()
    {
        var claimId = await AssignedClaimAsync();
        await Run(s => s.RejectAsync(claimId, fixture.OfficerId, "Not covered by the policy."));

        await Assert.ThrowsAsync<ClaimRuleViolationException>(() =>
            Run(s => s.SettleAsync(claimId, fixture.OfficerId, 1000m)));
    }

    [Fact]
    public async Task Settle_while_info_is_requested_is_blocked()
    {
        var claimId = await AssignedClaimAsync();
        await Run(s => s.RequestInfoAsync(claimId, fixture.OfficerId, "Please send photos of the damage."));

        await Assert.ThrowsAsync<ClaimRuleViolationException>(() =>
            Run(s => s.SettleAsync(claimId, fixture.OfficerId, 1000m)));
    }

    [Fact]
    public async Task Settle_above_the_coverage_limit_is_blocked()
    {
        var claimId = await AssignedClaimAsync();

        await Assert.ThrowsAsync<ClaimRuleViolationException>(() =>
            Run(s => s.SettleAsync(claimId, fixture.OfficerId, MotorCoverageLimit + 1)));
    }

    [Fact]
    public async Task Assigned_officer_can_adjust_the_reserve_while_open()
    {
        var claimId = await AssignedClaimAsync();

        await Run(s => s.SetReserveAsync(claimId, fixture.OfficerId, 3100m));
        await Run(s => s.RequestInfoAsync(claimId, fixture.OfficerId, "Please send the workshop quote."));
        await Run(s => s.SetReserveAsync(claimId, fixture.OfficerId, 3600m));

        Assert.Equal(3600m, (await LoadAsync(claimId)).ReserveAmount);
    }

    [Fact]
    public async Task Reserve_above_the_coverage_limit_is_blocked()
    {
        var claimId = await AssignedClaimAsync();

        await Assert.ThrowsAsync<ClaimRuleViolationException>(() =>
            Run(s => s.SetReserveAsync(claimId, fixture.OfficerId, MotorCoverageLimit + 1)));
    }

    [Fact]
    public async Task Reserve_of_zero_is_blocked()
    {
        var claimId = await AssignedClaimAsync();

        await Assert.ThrowsAsync<ClaimRuleViolationException>(() =>
            Run(s => s.SetReserveAsync(claimId, fixture.OfficerId, 0m)));
    }

    [Fact]
    public async Task Reserve_on_a_settled_claim_is_blocked()
    {
        var claimId = await AssignedClaimAsync();
        await Run(s => s.SettleAsync(claimId, fixture.OfficerId, 2000m));

        await Assert.ThrowsAsync<ClaimRuleViolationException>(() =>
            Run(s => s.SetReserveAsync(claimId, fixture.OfficerId, 2500m)));
    }

    [Fact]
    public async Task Reserve_on_an_unassigned_claim_is_blocked()
    {
        var claimId = await SubmitAsync(5000m);

        await Assert.ThrowsAsync<ClaimRuleViolationException>(() =>
            Run(s => s.SetReserveAsync(claimId, fixture.OfficerId, 4000m)));
    }

    [Fact]
    public async Task Only_the_assigned_officer_can_act()
    {
        var claimId = await AssignedClaimAsync();

        await Assert.ThrowsAsync<ClaimForbiddenException>(() =>
            Run(s => s.SettleAsync(claimId, fixture.OtherOfficerId, 1000m)));
        await Assert.ThrowsAsync<ClaimForbiddenException>(() =>
            Run(s => s.SetReserveAsync(claimId, fixture.OtherOfficerId, 1000m)));
    }

    [Fact]
    public async Task Assigning_an_already_assigned_claim_is_blocked()
    {
        var claimId = await AssignedClaimAsync();

        await Assert.ThrowsAsync<ClaimRuleViolationException>(() =>
            Run(s => s.AssignToMeAsync(claimId, fixture.OtherOfficerId)));
    }

    [Fact]
    public async Task Respond_when_no_info_was_requested_is_blocked()
    {
        var claimId = await AssignedClaimAsync();

        await Assert.ThrowsAsync<ClaimRuleViolationException>(() =>
            Run(s => s.RespondAsync(claimId, fixture.ClaimantId, "Here is more detail.")));
    }

    [Fact]
    public async Task Another_claimant_cannot_respond()
    {
        var claimId = await AssignedClaimAsync();
        await Run(s => s.RequestInfoAsync(claimId, fixture.OfficerId, "Please send photos of the damage."));

        await Assert.ThrowsAsync<ClaimNotFoundException>(() =>
            Run(s => s.RespondAsync(claimId, fixture.OtherClaimantId, "Not my claim.")));
    }

    [Fact]
    public async Task Second_officer_assigning_the_same_claim_at_the_same_time_fails()
    {
        var claimId = await SubmitAsync(5000m);
        await using var firstOfficerDb = fixture.CreateContext();
        await using var secondOfficerDb = fixture.CreateContext();
        await firstOfficerDb.Claims.SingleAsync(c => c.Id == claimId);
        await secondOfficerDb.Claims.SingleAsync(c => c.Id == claimId);

        await new ClaimService(firstOfficerDb, TimeProvider.System, publisher).AssignToMeAsync(claimId, fixture.OfficerId);

        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() =>
            new ClaimService(secondOfficerDb, TimeProvider.System, publisher).AssignToMeAsync(claimId, fixture.OtherOfficerId));

        var claim = await LoadAsync(claimId);
        Assert.Equal(fixture.OfficerId, claim.AssignedOfficerId);
        Assert.Equal(2, claim.StatusChanges.Count);
    }

    private async Task<Guid> SubmitAsync(decimal estimatedAmount) =>
        (await Run(s => s.SubmitAsync(fixture.ClaimantId, NewSubmitRequest(estimatedAmount)))).Id;

    private async Task<Guid> AssignedClaimAsync()
    {
        var claimId = await SubmitAsync(5000m);
        await Run(s => s.AssignToMeAsync(claimId, fixture.OfficerId));
        return claimId;
    }

    private SubmitClaimRequest NewSubmitRequest(decimal estimatedAmount, DateOnly? incidentDate = null) => new()
    {
        PolicyId = fixture.ClaimantMotorPolicyId,
        IncidentDate = incidentDate ?? Today().AddDays(-2),
        Location = "Jalan Ampang, Kuala Lumpur",
        Description = "Rear-ended at a traffic light, bumper damaged.",
        EstimatedAmount = estimatedAmount
    };

    private async Task<Claim> Run(Func<ClaimService, Task<Claim>> action)
    {
        await using var db = fixture.CreateContext();
        return await action(new ClaimService(db, TimeProvider.System, publisher));
    }

    private async Task<Claim> LoadAsync(Guid claimId)
    {
        await using var db = fixture.CreateContext();
        return await db.Claims
            .Include(c => c.StatusChanges)
            .Include(c => c.InfoRequests)
            .SingleAsync(c => c.Id == claimId);
    }

    private static DateOnly Today() => DateOnly.FromDateTime(DateTime.UtcNow);
}
