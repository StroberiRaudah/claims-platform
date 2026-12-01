using System.Net;
using System.Net.Http.Json;
using Claims.Api.Contracts;
using Claims.Api.Controllers;

namespace Claims.Api.Tests;

public class NotificationEndpointsTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    [Fact]
    public async Task Officer_is_notified_of_a_new_claim_and_can_mark_it_read()
    {
        var claimant = await factory.CreateClientForAsync(ApiFactory.ClaimantEmail);
        var policy = (await claimant.GetFromJsonAsync<List<PolicyResponse>>("/api/policies/mine", ApiFactory.Json))!.First();
        var submitResponse = await claimant.PostAsJsonAsync("/api/claims", new SubmitClaimRequest
        {
            PolicyId = policy.Id,
            IncidentDate = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(-1),
            Location = "Jalan Ampang, Kuala Lumpur",
            Description = "Rear-ended at a traffic light, bumper damaged.",
            EstimatedAmount = 2500m
        }, ApiFactory.Json);
        var claim = (await submitResponse.Content.ReadFromJsonAsync<ClaimDetailResponse>(ApiFactory.Json))!;
        var officer = await factory.CreateClientForAsync(ApiFactory.OfficerEmail);

        var notifications = await officer.GetFromJsonAsync<List<NotificationResponse>>("/api/notifications/mine", ApiFactory.Json);
        var notification = Assert.Single(notifications!, n => n.ClaimId == claim.Id);
        Assert.Contains(claim.ClaimNumber, notification.Message);
        Assert.False(notification.IsRead);

        var markRead = await officer.PostAsync("/api/notifications/mine/read", null);
        var afterRead = await officer.GetFromJsonAsync<List<NotificationResponse>>("/api/notifications/mine", ApiFactory.Json);

        Assert.Equal(HttpStatusCode.NoContent, markRead.StatusCode);
        Assert.All(afterRead!, n => Assert.True(n.IsRead));
        var claimantNotifications = await claimant.GetFromJsonAsync<List<NotificationResponse>>("/api/notifications/mine", ApiFactory.Json);
        Assert.DoesNotContain(claimantNotifications!, n => n.ClaimId == claim.Id);
    }
}
