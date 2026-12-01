using Claims.Api.Auth;
using Claims.Api.Contracts;
using Claims.Api.Domain;
using Claims.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Claims.Api.Controllers;

[ApiController]
[Route("api/policies")]
[Authorize(Roles = nameof(UserRole.Claimant))]
public class PoliciesController(ClaimQueries claimQueries) : ControllerBase
{
    [HttpGet("mine")]
    public async Task<ActionResult<IReadOnlyList<PolicyResponse>>> GetMine() =>
        Ok(await claimQueries.GetPoliciesForHolderAsync(User.GetUserId()));
}
