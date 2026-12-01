using Claims.Api.Auth;
using Claims.Api.Contracts;
using Claims.Api.Domain;
using Claims.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Claims.Api.Controllers;

[ApiController]
[Route("api/claims")]
[Authorize]
public class ClaimsController(ClaimService claimService, ClaimQueries claimQueries) : ControllerBase
{
    [HttpPost]
    [Authorize(Roles = nameof(UserRole.Claimant))]
    public async Task<ActionResult<ClaimDetailResponse>> Submit(SubmitClaimRequest request)
    {
        var claim = await claimService.SubmitAsync(User.GetUserId(), request);
        var detail = await claimQueries.GetDetailAsync(claim.Id, User.GetUserId(), UserRole.Claimant);
        return CreatedAtAction(nameof(GetById), new { id = claim.Id }, detail);
    }

    [HttpGet("mine")]
    [Authorize(Roles = nameof(UserRole.Claimant))]
    public async Task<ActionResult<IReadOnlyList<ClaimSummaryResponse>>> GetMine() =>
        Ok(await claimQueries.GetClaimsForClaimantAsync(User.GetUserId()));

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ClaimDetailResponse>> GetById(Guid id) =>
        await claimQueries.GetDetailAsync(id, User.GetUserId(), User.GetRole());

    [HttpPost("{id:guid}/respond")]
    [Authorize(Roles = nameof(UserRole.Claimant))]
    public async Task<ActionResult<ClaimDetailResponse>> Respond(Guid id, RespondToInfoRequest request)
    {
        await claimService.RespondAsync(id, User.GetUserId(), request.Response);
        return await claimQueries.GetDetailAsync(id, User.GetUserId(), UserRole.Claimant);
    }
}
