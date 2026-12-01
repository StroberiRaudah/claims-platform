using Claims.Api.Contracts;
using Claims.Api.Data;
using Claims.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace Claims.Api.Services;

public class ClaimQueries(ClaimsDbContext db)
{
    public async Task<IReadOnlyList<PolicyResponse>> GetPoliciesForHolderAsync(Guid holderId)
    {
        var policies = await db.Policies.AsNoTracking()
            .Where(p => p.HolderId == holderId)
            .OrderBy(p => p.PolicyNumber)
            .ToListAsync();

        return policies.Select(p => p.ToResponse()).ToList();
    }

    public async Task<IReadOnlyList<ClaimSummaryResponse>> GetClaimsForClaimantAsync(Guid claimantId)
    {
        var claims = await db.Claims.AsNoTracking()
            .Include(c => c.Policy)
            .Include(c => c.Claimant)
            .Include(c => c.AssignedOfficer)
            .Where(c => c.ClaimantId == claimantId)
            .OrderByDescending(c => c.SubmittedAt)
            .ToListAsync();

        return claims.Select(c => c.ToSummary(includeReserve: false)).ToList();
    }

    public async Task<IReadOnlyList<ClaimSummaryResponse>> GetQueueAsync(ClaimQueueFilter filter, Guid officerId)
    {
        var query = db.Claims.AsNoTracking()
            .Include(c => c.Policy)
            .Include(c => c.Claimant)
            .Include(c => c.AssignedOfficer)
            .AsQueryable();

        if (filter.Status is { } status)
        {
            query = query.Where(c => c.Status == status);
        }

        if (filter.Type is { } type)
        {
            query = query.Where(c => c.Type == type);
        }

        if (filter.AssignedToMe)
        {
            query = query.Where(c => c.AssignedOfficerId == officerId);
        }

        var claims = await query.OrderBy(c => c.SubmittedAt).ToListAsync();
        return claims.Select(c => c.ToSummary(includeReserve: true)).ToList();
    }

    public async Task<ClaimDetailResponse> GetDetailAsync(Guid claimId, Guid userId, UserRole role)
    {
        var claim = await db.Claims.AsNoTracking()
            .Include(c => c.Policy)
            .Include(c => c.Claimant)
            .Include(c => c.AssignedOfficer)
            .Include(c => c.InfoRequests).ThenInclude(r => r.RequestedBy)
            .Include(c => c.StatusChanges).ThenInclude(s => s.Actor)
            .AsSplitQuery()
            .SingleOrDefaultAsync(c => c.Id == claimId);

        if (claim is null || (role == UserRole.Claimant && claim.ClaimantId != userId))
        {
            throw new ClaimNotFoundException("Claim not found.");
        }

        var allowedActions = ClaimWorkflow.AllowedActions(claim, userId, role).Select(a => a.ToString()).ToList();
        return claim.ToDetail(includeReserve: role == UserRole.Officer, allowedActions);
    }
}
