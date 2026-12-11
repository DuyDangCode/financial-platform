using System.Security.Claims;
using FinancialPlatform.Api.Models.Request;
using FinancialPlatform.Api.Models.Response;
using FinancialPlatform.Application.Features.Authentication.DTOs;
using FinancialPlatform.Application.Features.Roles.Commands.AssignRole;
using FinancialPlatform.Application.Features.Roles.Commands.CreateRole;
using FinancialPlatform.Application.Features.Roles.Commands.RevokeRole;
using FinancialPlatform.Application.Features.Roles.DTOs;
using FinancialPlatform.Application.Features.Roles.Queries.ListRoles;
using FinancialPlatform.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FinancialPlatform.Api.Controllers;

[ApiController]
[Authorize(Roles = RoleNames.Administrator)]
[Route("api/[controller]")]
public class RoleController : ControllerBase
{
    private readonly ListRolesQueryHandler _listHandler;
    private readonly CreateRoleCommandHandler _createHandler;
    private readonly AssignRoleCommandHandler _assignHandler;
    private readonly RevokeRoleCommandHandler _revokeHandler;

    public RoleController(
        ListRolesQueryHandler listHandler,
        CreateRoleCommandHandler createHandler,
        AssignRoleCommandHandler assignHandler,
        RevokeRoleCommandHandler revokeHandler)
    {
        _listHandler = listHandler;
        _createHandler = createHandler;
        _assignHandler = assignHandler;
        _revokeHandler = revokeHandler;
    }

    [HttpGet("list")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<RoleResponse>>>> List(CancellationToken cancellationToken)
    {
        var result = await _listHandler.Handle(new ListRolesQuery(), cancellationToken);
        return Ok(ApiResponse<IReadOnlyList<RoleResponse>>.SuccessResponse(result));
    }

    [HttpPost("create")]
    public async Task<ActionResult<ApiResponse<RoleResponse>>> Create(
        [FromBody] CreateRoleRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _createHandler.Handle(new CreateRoleCommand(request.Name), cancellationToken);
        return Ok(ApiResponse<RoleResponse>.SuccessResponse(result, "Role created."));
    }

    [HttpPost("assign")]
    public async Task<ActionResult<ApiResponse<UserRoleResponse>>> Assign(
        [FromBody] AssignRoleRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var actorUserId))
            return Unauthorized();

        var result = await _assignHandler.Handle(
            new AssignRoleCommand(actorUserId, request.UserId, request.RoleName),
            cancellationToken);

        return Ok(ApiResponse<UserRoleResponse>.SuccessResponse(result, "Role assigned."));
    }

    [HttpPost("revoke")]
    public async Task<ActionResult<ApiResponse<MessageResponse>>> Revoke(
        [FromBody] RevokeRoleRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var actorUserId))
            return Unauthorized();

        var result = await _revokeHandler.Handle(
            new RevokeRoleCommand(actorUserId, request.UserId, request.RoleName),
            cancellationToken);

        return Ok(ApiResponse<MessageResponse>.SuccessResponse(result, result.Message));
    }

    private bool TryGetUserId(out Guid userId)
    {
        var value = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        return Guid.TryParse(value, out userId) && userId != Guid.Empty;
    }
}
