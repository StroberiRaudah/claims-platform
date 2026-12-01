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

    private async Task HandleAsync(ClaimEvent claimEvent)
    {
        await using var db = fixture.CreateContext();
        await new ClaimEventHandler(db, TimeProvider.System).HandleAsync(claimEvent);
    }

    private async Task<List<Domain.Notification>> NotificationsForClaimAsync(Guid claimId)
    {
        await using var db = fixture.CreateContext();
        return await db.Notifications.Where(n => n.ClaimId == claimId).ToListAsync();
    }
}
