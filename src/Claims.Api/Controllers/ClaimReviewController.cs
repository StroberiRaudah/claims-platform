using Claims.Api.Auth;
using Claims.Api.Contracts;
using Claims.Api.Domain;
using Claims.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Claims.Api.Controllers;

[ApiController]
[Route("api/claims")]
[Authorize(Roles = nameof(UserRole.Officer))]
public class ClaimReviewController(ClaimService claimService, ClaimQueries claimQueries) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<ClaimSummaryResponse>>> GetQueue([FromQuery] ClaimQueueFilter filter) =>
        Ok(await claimQueries.GetQueueAsync(filter, User.GetUserId()));

    [HttpPost("{id:guid}/assign")]
    public async Task<ActionResult<ClaimDetailResponse>> AssignToMe(Guid id)
    {
        await claimService.AssignToMeAsync(id, User.GetUserId());
        return await DetailAsync(id);
    }

    [HttpPost("{id:guid}/request-info")]
    public async Task<ActionResult<ClaimDetailResponse>> RequestInfo(Guid id, RequestInfoRequest request)
    {
        await claimService.RequestInfoAsync(id, User.GetUserId(), request.Question);
        return await DetailAsync(id);
    }

    [HttpPost("{id:guid}/reserve")]
    public async Task<ActionResult<ClaimDetailResponse>> SetReserve(Guid id, SetReserveRequest request)
    {
        await claimService.SetReserveAsync(id, User.GetUserId(), request.Amount!.Value);
        return await DetailAsync(id);
    }

    [HttpPost("{id:guid}/settle")]
    public async Task<ActionResult<ClaimDetailResponse>> Settle(Guid id, SettleClaimRequest request)
    {
        await claimService.SettleAsync(id, User.GetUserId(), request.Amount!.Value);
        return await DetailAsync(id);
    }

    [HttpPost("{id:guid}/reject")]
    public async Task<ActionResult<ClaimDetailResponse>> Reject(Guid id, RejectClaimRequest request)
    {
        await claimService.RejectAsync(id, User.GetUserId(), request.Reason);
        return await DetailAsync(id);
    }

    private Task<ClaimDetailResponse> DetailAsync(Guid id) =>
        claimQueries.GetDetailAsync(id, User.GetUserId(), UserRole.Officer);
}
