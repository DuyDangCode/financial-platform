using System.Security.Claims;
using FinancialPlatform.Api.Models.Response;
using FinancialPlatform.Application.Features.Permissions.DTOs;
using FinancialPlatform.Application.Features.Permissions.Queries.GetCurrentUserPermissions;
using FinancialPlatform.Application.Features.Permissions.Queries.GetPermissionMatrix;
using FinancialPlatform.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FinancialPlatform.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/[controller]")]
public class PermissionController : ControllerBase
{
    private readonly GetCurrentUserPermissionsQueryHandler _getMeHandler;
    private readonly GetPermissionMatrixQueryHandler _getMatrixHandler;

    public PermissionController(
        GetCurrentUserPermissionsQueryHandler getMeHandler,
        GetPermissionMatrixQueryHandler getMatrixHandler)
    {
        _getMeHandler = getMeHandler;
        _getMatrixHandler = getMatrixHandler;
    }

    [HttpGet("me")]
    public async Task<ActionResult<ApiResponse<UserPermissionsResponse>>> Me(CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
            return Unauthorized();

        var result = await _getMeHandler.Handle(new GetCurrentUserPermissionsQuery(userId), cancellationToken);
        return Ok(ApiResponse<UserPermissionsResponse>.SuccessResponse(result));
    }

    [Authorize(Roles = RoleNames.Administrator)]
    [HttpGet("matrix")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<RolePermissionGroupDto>>>> Matrix(CancellationToken cancellationToken)
    {
        var result = await _getMatrixHandler.Handle(new GetPermissionMatrixQuery(), cancellationToken);
        return Ok(ApiResponse<IReadOnlyList<RolePermissionGroupDto>>.SuccessResponse(result));
    }

    private bool TryGetUserId(out Guid userId)
    {
        var value = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        return Guid.TryParse(value, out userId) && userId != Guid.Empty;
    }
}
