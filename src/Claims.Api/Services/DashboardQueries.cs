using Claims.Api.Contracts;
using Claims.Api.Data;
using Claims.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace Claims.Api.Services;

public class DashboardQueries(ClaimsDbContext db, TimeProvider clock)
{
    public async Task<ExposureResponse> GetExposureAsync()
    {
        var outstanding = await ProjectClaims(db.Claims.Where(c => DashboardCalculator.OutstandingStatuses.Contains(c.Status)))
            .ToListAsync();

        return DashboardCalculator.Exposure(outstanding);
    }

    public async Task<WorkloadResponse> GetWorkloadAsync()
    {
        var now = clock.GetUtcNow();
        var windowStart = now - DashboardCalculator.PerformanceWindow;

        var officers = await db.Users.AsNoTracking()
            .Where(u => u.Role == UserRole.Officer)
            .Select(u => new DashboardOfficer(u.Id, u.FullName))
            .ToListAsync();

        var relevantClaims = await ProjectClaims(db.Claims.Where(c =>
                DashboardCalculator.OutstandingStatuses.Contains(c.Status) || c.DecidedAt >= windowStart))
            .ToListAsync();

        return DashboardCalculator.Workload(officers, relevantClaims, now);
    }

    private static IQueryable<DashboardClaim> ProjectClaims(IQueryable<Claim> claims) =>
        claims.AsNoTracking().Select(c => new DashboardClaim(
            c.AssignedOfficerId,
            c.Status,
            c.Type,
            c.Policy.Currency,
            c.ReserveAmount,
            c.SubmittedAt,
            c.DecidedAt));
}
