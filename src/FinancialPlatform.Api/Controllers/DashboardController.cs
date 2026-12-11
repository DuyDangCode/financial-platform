using System.Security.Claims;
using FinancialPlatform.Api.Models.Response;
using FinancialPlatform.Application.Features.Dashboard.DTOs;
using FinancialPlatform.Application.Features.Dashboard.Queries.GetInvestorDashboard;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FinancialPlatform.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/[controller]")]
public class DashboardController : ControllerBase
{
    private readonly GetInvestorDashboardQueryHandler _overviewHandler;

    public DashboardController(GetInvestorDashboardQueryHandler overviewHandler)
    {
        _overviewHandler = overviewHandler;
    }

    [HttpGet("overview")]
    public async Task<ActionResult<ApiResponse<InvestorDashboardResponse>>> Overview(
        CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        var result = await _overviewHandler.Handle(new GetInvestorDashboardQuery(userId), cancellationToken);
        return Ok(ApiResponse<InvestorDashboardResponse>.SuccessResponse(result));
    }

    private bool TryGetUserId(out Guid userId)
    {
        var value = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        return Guid.TryParse(value, out userId) && userId != Guid.Empty;
    }
}
