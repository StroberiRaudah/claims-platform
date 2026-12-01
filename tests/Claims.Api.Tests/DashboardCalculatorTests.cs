using Claims.Api.Domain;
using Claims.Api.Services;

namespace Claims.Api.Tests;

public class DashboardCalculatorTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 2, 9, 0, 0, TimeSpan.Zero);
    private static readonly DashboardOfficer Sarah = new(Guid.NewGuid(), "Sarah Lim");
    private static readonly DashboardOfficer Daniel = new(Guid.NewGuid(), "Daniel Wong");

    [Fact]
    public void Exposure_is_the_sum_of_reserves_on_outstanding_claims_per_currency()
    {
        DashboardClaim[] claims =
        [
            Claim(ClaimStatus.Submitted, "MYR", 1000m),
            Claim(ClaimStatus.UnderReview, "MYR", 2500m),
            Claim(ClaimStatus.InfoRequested, "MYR", 500m),
            Claim(ClaimStatus.Settled, "MYR", 9000m),
            Claim(ClaimStatus.Rejected, "MYR", 7000m),
            Claim(ClaimStatus.UnderReview, "SGD", 3000m)
        ];

        var exposure = DashboardCalculator.Exposure(claims);

        Assert.Equal(["MYR", "SGD"], exposure.ByCurrency.Select(c => c.Currency));
        var myr = exposure.ByCurrency[0];
        Assert.Equal(4000m, myr.TotalReserve);
        Assert.Equal(3, myr.OutstandingClaims);
        var sgd = exposure.ByCurrency[1];
        Assert.Equal(3000m, sgd.TotalReserve);
        Assert.Equal(1, sgd.OutstandingClaims);
    }

    [Fact]
    public void Exposure_breaks_down_by_status_and_type()
    {
        DashboardClaim[] claims =
        [
            Claim(ClaimStatus.Submitted, "MYR", 1000m, InsuranceType.Motor),
            Claim(ClaimStatus.UnderReview, "MYR", 2500m, InsuranceType.Property),
            Claim(ClaimStatus.UnderReview, "MYR", 500m, InsuranceType.Motor)
        ];

        var myr = Assert.Single(DashboardCalculator.Exposure(claims).ByCurrency);

        Assert.Equal(1000m, myr.ByStatus.Single(s => s.Name == "Submitted").TotalReserve);
        Assert.Equal(3000m, myr.ByStatus.Single(s => s.Name == "UnderReview").TotalReserve);
        Assert.Equal(1500m, myr.ByType.Single(t => t.Name == "Motor").TotalReserve);
        Assert.Equal(2500m, myr.ByType.Single(t => t.Name == "Property").TotalReserve);
    }

    [Fact]
    public void Settling_a_claim_removes_it_from_exposure()
    {
        var before = DashboardCalculator.Exposure([Claim(ClaimStatus.UnderReview, "MYR", 4200m), Claim(ClaimStatus.Submitted, "MYR", 800m)]);
        var after = DashboardCalculator.Exposure([Claim(ClaimStatus.Settled, "MYR", 4200m), Claim(ClaimStatus.Submitted, "MYR", 800m)]);

        Assert.Equal(5000m, before.ByCurrency.Single().TotalReserve);
        Assert.Equal(800m, after.ByCurrency.Single().TotalReserve);
    }

    [Fact]
    public void No_outstanding_claims_means_no_exposure()
    {
        Assert.Empty(DashboardCalculator.Exposure([Claim(ClaimStatus.Rejected, "MYR", 1000m)]).ByCurrency);
    }

    [Fact]
    public void Workload_counts_open_and_recently_decided_claims_per_officer()
    {
        DashboardClaim[] claims =
        [
            Claim(ClaimStatus.UnderReview, "MYR", 1000m, officer: Sarah),
            Claim(ClaimStatus.InfoRequested, "MYR", 1000m, officer: Sarah),
            Decided(ClaimStatus.Settled, Sarah, submittedDaysAgo: 10, decidedDaysAgo: 6),
            Decided(ClaimStatus.Rejected, Sarah, submittedDaysAgo: 5, decidedDaysAgo: 3),
            Decided(ClaimStatus.Settled, Sarah, submittedDaysAgo: 60, decidedDaysAgo: 45),
            Claim(ClaimStatus.Submitted, "MYR", 1000m),
            Claim(ClaimStatus.Submitted, "SGD", 1000m)
        ];

        var workload = DashboardCalculator.Workload([Sarah, Daniel], claims, Now);

        Assert.Equal(2, workload.UnassignedClaims);
        Assert.Equal(["Daniel Wong", "Sarah Lim"], workload.Officers.Select(o => o.OfficerName));
        var sarah = workload.Officers.Single(o => o.OfficerId == Sarah.Id);
        Assert.Equal(1, sarah.UnderReview);
        Assert.Equal(1, sarah.InfoRequested);
        Assert.Equal(2, sarah.OpenClaims);
        Assert.Equal(2, sarah.DecidedLast30Days);
        Assert.Equal(3.0, sarah.AverageDaysToDecision);
        var daniel = workload.Officers.Single(o => o.OfficerId == Daniel.Id);
        Assert.Equal(0, daniel.OpenClaims);
        Assert.Null(daniel.AverageDaysToDecision);
    }

    private static DashboardClaim Claim(ClaimStatus status, string currency, decimal reserve, InsuranceType type = InsuranceType.Motor, DashboardOfficer? officer = null) =>
        new(officer?.Id, status, type, currency, reserve, Now.AddDays(-2), null);

    private static DashboardClaim Decided(ClaimStatus status, DashboardOfficer officer, int submittedDaysAgo, int decidedDaysAgo) =>
        new(officer.Id, status, InsuranceType.Motor, "MYR", 1000m, Now.AddDays(-submittedDaysAgo), Now.AddDays(-decidedDaysAgo));
}
