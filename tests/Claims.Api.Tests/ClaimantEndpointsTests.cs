using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Claims.Api.Contracts;
using Claims.Api.Domain;

namespace Claims.Api.Tests;

public class ClaimantEndpointsTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    [Fact]
    public async Task Claimant_cannot_see_another_claimants_claim()
    {
        var otherClaimant = await factory.CreateClientForAsync(ApiFactory.OtherClaimantEmail);
        var otherClaim = await SubmitClaimAsync(otherClaimant);
        var claimant = await factory.CreateClientForAsync(ApiFactory.ClaimantEmail);

        var detailResponse = await claimant.GetAsync($"/api/claims/{otherClaim.Id}");
        var respondResponse = await claimant.PostAsJsonAsync($"/api/claims/{otherClaim.Id}/respond", new { response = "Not my claim." });
        var myClaims = await claimant.GetFromJsonAsync<List<ClaimSummaryResponse>>("/api/claims/mine", ApiFactory.Json);

        Assert.Equal(HttpStatusCode.NotFound, detailResponse.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, respondResponse.StatusCode);
        Assert.DoesNotContain(myClaims!, c => c.Id == otherClaim.Id);
    }

    [Fact]
    public async Task Submit_returns_201_with_claim_number_and_hides_the_reserve()
    {
        var claimant = await factory.CreateClientForAsync(ApiFactory.ClaimantEmail);
        var policy = (await GetMyPoliciesAsync(claimant)).First(p => p.Type == InsuranceType.Motor);

        var response = await claimant.PostAsJsonAsync("/api/claims", NewSubmitRequest(policy.Id), ApiFactory.Json);
        var claim = await response.Content.ReadFromJsonAsync<ClaimDetailResponse>(ApiFactory.Json);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal($"/api/claims/{claim!.Id}", response.Headers.Location!.AbsolutePath);
        Assert.StartsWith("CLM-", claim.ClaimNumber);
        Assert.Equal(ClaimStatus.Submitted, claim.Status);
        Assert.Null(claim.ReserveAmount);
        Assert.Empty(claim.AllowedActions);
        Assert.Single(claim.Timeline);
    }

    [Fact]
    public async Task My_claims_lists_the_new_claim()
    {
        var claimant = await factory.CreateClientForAsync(ApiFactory.ClaimantEmail);
        var claim = await SubmitClaimAsync(claimant);

        var myClaims = await claimant.GetFromJsonAsync<List<ClaimSummaryResponse>>("/api/claims/mine", ApiFactory.Json);

        var listed = Assert.Single(myClaims!, c => c.Id == claim.Id);
        Assert.Equal(claim.ClaimNumber, listed.ClaimNumber);
        Assert.Null(listed.ReserveAmount);
    }

    [Fact]
    public async Task Submit_with_bad_input_returns_400_with_field_errors()
    {
        var claimant = await factory.CreateClientForAsync(ApiFactory.ClaimantEmail);

        var response = await claimant.PostAsJsonAsync("/api/claims", new { estimatedAmount = 0 });
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        var errors = problem.GetProperty("errors");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.True(errors.TryGetProperty("PolicyId", out _));
        Assert.True(errors.TryGetProperty("EstimatedAmount", out _));
        Assert.True(errors.TryGetProperty("Description", out _));
    }

    [Fact]
    public async Task Submit_on_another_claimants_policy_returns_404()
    {
        var otherClaimant = await factory.CreateClientForAsync(ApiFactory.OtherClaimantEmail);
        var otherPolicy = (await GetMyPoliciesAsync(otherClaimant)).First();
        var claimant = await factory.CreateClientForAsync(ApiFactory.ClaimantEmail);

        var response = await claimant.PostAsJsonAsync("/api/claims", NewSubmitRequest(otherPolicy.Id), ApiFactory.Json);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Policies_mine_returns_only_the_claimants_policies()
    {
        var claimant = await factory.CreateClientForAsync(ApiFactory.ClaimantEmail);

        var policies = await GetMyPoliciesAsync(claimant);

        Assert.Equal(["POL-MY-M-0001", "POL-MY-P-0002"], policies.Select(p => p.PolicyNumber));
    }

    [Fact]
    public async Task Officer_cannot_submit_a_claim()
    {
        var officer = await factory.CreateClientForAsync(ApiFactory.OfficerEmail);

        var response = await officer.PostAsJsonAsync("/api/claims", NewSubmitRequest(Guid.NewGuid()), ApiFactory.Json);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Request_without_token_returns_401()
    {
        var response = await factory.CreateClient().GetAsync("/api/claims/mine");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Officer_sees_the_reserve_and_can_assign()
    {
        var claimant = await factory.CreateClientForAsync(ApiFactory.ClaimantEmail);
        var claim = await SubmitClaimAsync(claimant);
        var officer = await factory.CreateClientForAsync(ApiFactory.OfficerEmail);

        var detail = await officer.GetFromJsonAsync<ClaimDetailResponse>($"/api/claims/{claim.Id}", ApiFactory.Json);

        Assert.Equal(3500m, detail!.ReserveAmount);
        Assert.Equal(["Assign"], detail.AllowedActions);
    }

    private static async Task<List<PolicyResponse>> GetMyPoliciesAsync(HttpClient client) =>
        (await client.GetFromJsonAsync<List<PolicyResponse>>("/api/policies/mine", ApiFactory.Json))!;

    private static async Task<ClaimDetailResponse> SubmitClaimAsync(HttpClient client)
    {
        var policy = (await GetMyPoliciesAsync(client)).First();
        var response = await client.PostAsJsonAsync("/api/claims", NewSubmitRequest(policy.Id), ApiFactory.Json);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<ClaimDetailResponse>(ApiFactory.Json))!;
    }

    private static SubmitClaimRequest NewSubmitRequest(Guid policyId) => new()
    {
        PolicyId = policyId,
        IncidentDate = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(-3),
        Location = "Jalan Ampang, Kuala Lumpur",
        Description = "Rear-ended at a traffic light, bumper damaged.",
        EstimatedAmount = 3500m
    };
}
