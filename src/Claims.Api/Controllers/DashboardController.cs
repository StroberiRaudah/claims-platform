using Claims.Api.Contracts;
using Claims.Api.Domain;
using Claims.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Claims.Api.Controllers;

[ApiController]
[Route("api/dashboard")]
[Authorize(Roles = nameof(UserRole.Officer))]
public class DashboardController(DashboardQueries dashboardQueries) : ControllerBase
{
    [HttpGet("exposure")]
    public async Task<ActionResult<ExposureResponse>> GetExposure() =>
        await dashboardQueries.GetExposureAsync();

    [HttpGet("workload")]
    public async Task<ActionResult<WorkloadResponse>> GetWorkload() =>
        await dashboardQueries.GetWorkloadAsync();
}
