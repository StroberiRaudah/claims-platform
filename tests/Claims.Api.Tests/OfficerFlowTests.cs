using System.Net;
using System.Net.Http.Json;
using Claims.Api.Contracts;
using Claims.Api.Domain;

namespace Claims.Api.Tests;

public class OfficerFlowTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    [Fact]
    public async Task Full_flow_submit_assign_request_info_respond_set_reserve_settle()
    {
        var claimant = await factory.CreateClientForAsync(ApiFactory.ClaimantEmail);
        var officer = await factory.CreateClientForAsync(ApiFactory.OfficerEmail);
        var motorPolicy = (await claimant.GetFromJsonAsync<List<PolicyResponse>>("/api/policies/mine", ApiFactory.Json))!
            .First(p => p.Type == InsuranceType.Motor);

        var submitted = await ReadClaimAsync(await claimant.PostAsJsonAsync("/api/claims", new SubmitClaimRequest
        {
            PolicyId = motorPolicy.Id,
            IncidentDate = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(-1),
            Location = "Federal Highway, Petaling Jaya",
            Description = "Side mirror and front door damaged by a passing lorry.",
            EstimatedAmount = 5000m
        }, ApiFactory.Json), HttpStatusCode.Created);
        var claimUrl = $"/api/claims/{submitted.Id}";

        var waitingQueue = await officer.GetFromJsonAsync<List<ClaimSummaryResponse>>("/api/claims?status=Submitted&type=Motor", ApiFactory.Json);
        Assert.Contains(waitingQueue!, c => c.Id == submitted.Id);

        var assigned = await ReadClaimAsync(await officer.PostAsync($"{claimUrl}/assign", null));
        Assert.Equal(ClaimStatus.UnderReview, assigned.Status);
        var myQueue = await officer.GetFromJsonAsync<List<ClaimSummaryResponse>>("/api/claims?assignedToMe=true", ApiFactory.Json);
        Assert.Contains(myQueue!, c => c.Id == submitted.Id);

        var infoRequested = await ReadClaimAsync(await officer.PostAsJsonAsync($"{claimUrl}/request-info", new { question = "Please share the workshop quotation." }));
        Assert.Equal(ClaimStatus.InfoRequested, infoRequested.Status);

        var settleTooEarly = await officer.PostAsJsonAsync($"{claimUrl}/settle", new { amount = 4000m });
        Assert.Equal(HttpStatusCode.Conflict, settleTooEarly.StatusCode);

        var claimantView = await claimant.GetFromJsonAsync<ClaimDetailResponse>(claimUrl, ApiFactory.Json);
        Assert.Equal(["Respond"], claimantView!.AllowedActions);
        Assert.Equal("Please share the workshop quotation.", Assert.Single(claimantView.InfoRequests).Question);

        var responded = await ReadClaimAsync(await claimant.PostAsJsonAsync($"{claimUrl}/respond", new { response = "Quotation from Auto Bengkel: MYR 4,200." }));
        Assert.Equal(ClaimStatus.UnderReview, responded.Status);

        var reserved = await ReadClaimAsync(await officer.PostAsJsonAsync($"{claimUrl}/reserve", new { amount = 4200m }));
        Assert.Equal(4200m, reserved.ReserveAmount);

        var settled = await ReadClaimAsync(await officer.PostAsJsonAsync($"{claimUrl}/settle", new { amount = 4200m }));
        Assert.Equal(ClaimStatus.Settled, settled.Status);
        Assert.Equal(4200m, settled.SettledAmount);
        Assert.NotNull(settled.DecidedAt);
        Assert.Empty(settled.AllowedActions);
        Assert.Equal(
            [ClaimStatus.Submitted, ClaimStatus.UnderReview, ClaimStatus.InfoRequested, ClaimStatus.UnderReview, ClaimStatus.Settled],
            settled.Timeline.Select(t => t.ToStatus));

        var claimantFinalView = await claimant.GetFromJsonAsync<ClaimDetailResponse>(claimUrl, ApiFactory.Json);
        Assert.Equal(ClaimStatus.Settled, claimantFinalView!.Status);
        Assert.Null(claimantFinalView.ReserveAmount);

        var claimantQueueAttempt = await claimant.GetAsync("/api/claims");
        Assert.Equal(HttpStatusCode.Forbidden, claimantQueueAttempt.StatusCode);
    }

    private static async Task<ClaimDetailResponse> ReadClaimAsync(HttpResponseMessage response, HttpStatusCode expected = HttpStatusCode.OK)
    {
        Assert.Equal(expected, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<ClaimDetailResponse>(ApiFactory.Json))!;
    }
}
