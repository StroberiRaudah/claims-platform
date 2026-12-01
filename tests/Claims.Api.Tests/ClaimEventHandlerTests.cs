using Claims.Api.Contracts;
using Claims.Api.Events;
using Claims.Api.Services;
using Microsoft.EntityFrameworkCore;

namespace Claims.Api.Tests;

public class ClaimEventHandlerTests(PostgresFixture fixture) : IClassFixture<PostgresFixture>
{
    [Fact]
    public async Task Claim_submitted_notifies_every_officer()
    {
        var submitted = await SubmitClaimAsync();

        await HandleAsync(submitted);

        var notifications = await NotificationsForClaimAsync(submitted.ClaimId);
        Assert.Equal(
            new[] { fixture.OfficerId, fixture.OtherOfficerId }.Order(),
            notifications.Select(n => n.UserId).Order());
        Assert.All(notifications, n => Assert.Equal($"New claim {submitted.ClaimNumber} is waiting in the queue.", n.Message));
    }

    [Fact]
    public async Task Info_requested_notifies_the_claimant()
    {
        var submitted = await SubmitClaimAsync();
        var infoRequested = submitted with { EventId = Guid.NewGuid(), Type = ClaimEventType.InfoRequested, OfficerId = fixture.OfficerId };

        await HandleAsync(infoRequested);

        var notification = Assert.Single(await NotificationsForClaimAsync(submitted.ClaimId));
        Assert.Equal(fixture.ClaimantId, notification.UserId);
        Assert.Equal($"More information is needed for claim {submitted.ClaimNumber}.", notification.Message);
        Assert.False(notification.IsRead);
    }

    [Fact]
    public async Task Info_provided_notifies_the_assigned_officer()
    {
        var submitted = await SubmitClaimAsync();
        var infoProvided = submitted with { EventId = Guid.NewGuid(), Type = ClaimEventType.InfoProvided, OfficerId = fixture.OtherOfficerId };

        await HandleAsync(infoProvided);

        Assert.Equal(fixture.OtherOfficerId, Assert.Single(await NotificationsForClaimAsync(submitted.ClaimId)).UserId);
    }

    [Theory]
    [InlineData(ClaimEventType.ClaimAssigned, "is now under review")]
    [InlineData(ClaimEventType.ClaimSettled, "has been settled")]
    [InlineData(ClaimEventType.ClaimRejected, "was rejected")]
    public async Task Decisions_and_progress_notify_the_claimant(ClaimEventType type, string expectedText)
    {
        var submitted = await SubmitClaimAsync();

        await HandleAsync(submitted with { EventId = Guid.NewGuid(), Type = type, OfficerId = fixture.OfficerId });

        var notification = Assert.Single(await NotificationsForClaimAsync(submitted.ClaimId));
        Assert.Equal(fixture.ClaimantId, notification.UserId);
        Assert.Contains(expectedText, notification.Message);
    }

    [Fact]
    public async Task Same_event_delivered_twice_creates_one_notification()
    {
        var submitted = await SubmitClaimAsync();
        var settled = submitted with { EventId = Guid.NewGuid(), Type = ClaimEventType.ClaimSettled, OfficerId = fixture.OfficerId };

        var firstDelivery = await HandleAsync(settled);
        var secondDelivery = await HandleAsync(settled);

        Assert.True(firstDelivery);
        Assert.False(secondDelivery);
        Assert.Single(await NotificationsForClaimAsync(submitted.ClaimId));
        await using var db = fixture.CreateContext();
        Assert.True(await db.ProcessedEvents.AnyAsync(p => p.EventId == settled.EventId));
    }

    [Fact]
    public async Task Same_event_handled_at_the_same_time_creates_one_set_of_notifications()
    {
        var submitted = await SubmitClaimAsync();

        var deliveries = await Task.WhenAll(HandleAsync(submitted), HandleAsync(submitted), HandleAsync(submitted));

        Assert.Equal(1, deliveries.Count(handled => handled));
        Assert.Equal(2, (await NotificationsForClaimAsync(submitted.ClaimId)).Count);
    }

    [Fact]
    public async Task Different_events_for_the_same_claim_are_both_handled()
    {
        var submitted = await SubmitClaimAsync();
        var assigned = submitted with { EventId = Guid.NewGuid(), Type = ClaimEventType.ClaimAssigned, OfficerId = fixture.OfficerId };
        var settled = submitted with { EventId = Guid.NewGuid(), Type = ClaimEventType.ClaimSettled, OfficerId = fixture.OfficerId };

        Assert.True(await HandleAsync(assigned));
        Assert.True(await HandleAsync(settled));

        Assert.Equal(2, (await NotificationsForClaimAsync(submitted.ClaimId)).Count);
    }

    private async Task<ClaimEvent> SubmitClaimAsync()
    {
        var publisher = new FakeEventPublisher();
        await using var db = fixture.CreateContext();
        await new ClaimService(db, TimeProvider.System, publisher).SubmitAsync(fixture.ClaimantId, new SubmitClaimRequest
        {
            PolicyId = fixture.ClaimantMotorPolicyId,
            IncidentDate = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(-1),
            Location = "Jalan Ampang, Kuala Lumpur",
            Description = "Windscreen cracked by a stone on the highway.",
            EstimatedAmount = 900m
        });
        return Assert.Single(publisher.Published);
    }

    private async Task<bool> HandleAsync(ClaimEvent claimEvent)
    {
        await using var db = fixture.CreateContext();
        return await new ClaimEventHandler(db, TimeProvider.System).HandleAsync(claimEvent);
    }

    private async Task<List<Domain.Notification>> NotificationsForClaimAsync(Guid claimId)
    {
        await using var db = fixture.CreateContext();
        return await db.Notifications.Where(n => n.ClaimId == claimId).ToListAsync();
    }
}
