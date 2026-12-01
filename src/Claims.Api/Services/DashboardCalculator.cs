using Claims.Api.Contracts;
using Claims.Api.Domain;

namespace Claims.Api.Services;

public record DashboardClaim(
    Guid? AssignedOfficerId,
    ClaimStatus Status,
    InsuranceType Type,
    string Currency,
    decimal ReserveAmount,
    DateTimeOffset SubmittedAt,
    DateTimeOffset? DecidedAt);

public record DashboardOfficer(Guid Id, string FullName);

public static class DashboardCalculator
{
    public static readonly ClaimStatus[] OutstandingStatuses =
        [ClaimStatus.Submitted, ClaimStatus.UnderReview, ClaimStatus.InfoRequested];

    public static readonly TimeSpan PerformanceWindow = TimeSpan.FromDays(30);

    public static ExposureResponse Exposure(IEnumerable<DashboardClaim> claims) =>
        new(claims
            .Where(c => OutstandingStatuses.Contains(c.Status))
            .GroupBy(c => c.Currency)
            .OrderBy(group => group.Key)
            .Select(group => new CurrencyExposure(
                group.Key,
                group.Sum(c => c.ReserveAmount),
                group.Count(),
                Breakdown(group, c => c.Status.ToString()),
                Breakdown(group, c => c.Type.ToString())))
            .ToList());

    public static WorkloadResponse Workload(IEnumerable<DashboardOfficer> officers, IReadOnlyCollection<DashboardClaim> claims, DateTimeOffset now)
    {
        var windowStart = now - PerformanceWindow;

        var officerWorkloads = officers
            .OrderBy(o => o.FullName)
            .Select(officer =>
            {
                var assigned = claims.Where(c => c.AssignedOfficerId == officer.Id).ToList();
                var underReview = assigned.Count(c => c.Status == ClaimStatus.UnderReview);
                var infoRequested = assigned.Count(c => c.Status == ClaimStatus.InfoRequested);
                var decidedRecently = assigned.Where(c => c.DecidedAt >= windowStart).ToList();

                return new OfficerWorkload(
                    officer.Id,
                    officer.FullName,
                    underReview,
                    infoRequested,
                    underReview + infoRequested,
                    decidedRecently.Count,
                    decidedRecently.Count == 0
                        ? null
                        : Math.Round(decidedRecently.Average(c => (c.DecidedAt!.Value - c.SubmittedAt).TotalDays), 1));
            })
            .ToList();

        var unassigned = claims.Count(c => c.AssignedOfficerId is null && c.Status == ClaimStatus.Submitted);
        return new WorkloadResponse(officerWorkloads, unassigned);
    }

    private static IReadOnlyList<ExposureBreakdown> Breakdown(IEnumerable<DashboardClaim> claims, Func<DashboardClaim, string> groupName) =>
        claims
            .GroupBy(groupName)
            .OrderBy(group => group.Key)
            .Select(group => new ExposureBreakdown(group.Key, group.Sum(c => c.ReserveAmount), group.Count()))
            .ToList();
}
