using System.Security.Claims;
using FinancialPlatform.Api.Models.Request;
using FinancialPlatform.Api.Models.Response;
using FinancialPlatform.Application.Features.Users.Commands.UpdateCurrentUserProfile;
using FinancialPlatform.Application.Features.Users.Commands.UpdateUserStatus;
using FinancialPlatform.Application.Features.Users.DTOs;
using FinancialPlatform.Application.Features.Users.Queries.GetCurrentUserActivity;
using FinancialPlatform.Application.Features.Users.Queries.GetCurrentUserProfile;
using FinancialPlatform.Application.Features.Users.Queries.ListUsers;
using FinancialPlatform.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FinancialPlatform.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/[controller]")]
public class UserController : ControllerBase
{
    private readonly GetCurrentUserProfileQueryHandler _getMeHandler;
    private readonly UpdateCurrentUserProfileCommandHandler _updateMeHandler;
    private readonly GetCurrentUserActivityQueryHandler _getActivityHandler;
    private readonly ListUsersQueryHandler _listUsersHandler;
    private readonly UpdateUserStatusCommandHandler _updateStatusHandler;

    public UserController(
        GetCurrentUserProfileQueryHandler getMeHandler,
        UpdateCurrentUserProfileCommandHandler updateMeHandler,
        GetCurrentUserActivityQueryHandler getActivityHandler,
        ListUsersQueryHandler listUsersHandler,
        UpdateUserStatusCommandHandler updateStatusHandler)
    {
        _getMeHandler = getMeHandler;
        _updateMeHandler = updateMeHandler;
        _getActivityHandler = getActivityHandler;
        _listUsersHandler = listUsersHandler;
        _updateStatusHandler = updateStatusHandler;
    }

    [HttpGet("me")]
    public async Task<ActionResult<ApiResponse<UserProfileResponse>>> Me(CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
            return Unauthorized();

        var result = await _getMeHandler.Handle(new GetCurrentUserProfileQuery(userId), cancellationToken);
        return Ok(ApiResponse<UserProfileResponse>.SuccessResponse(result));
    }

    [HttpPost("me/update")]
    public async Task<ActionResult<ApiResponse<UserProfileResponse>>> UpdateMe(
        [FromBody] UpdateProfileRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
            return Unauthorized();

        var result = await _updateMeHandler.Handle(
            new UpdateCurrentUserProfileCommand(
                userId,
                request.FirstName,
                request.LastName,
                request.DisplayName,
                request.PhoneNumber),
            cancellationToken);

        return Ok(ApiResponse<UserProfileResponse>.SuccessResponse(result, "Profile updated."));
    }

    [HttpGet("me/activity")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<AuditLogDto>>>> MyActivity(
        [FromQuery] int limit = 50,
        CancellationToken cancellationToken = default)
    {
        if (!TryGetUserId(out var userId))
            return Unauthorized();

        var result = await _getActivityHandler.Handle(
            new GetCurrentUserActivityQuery(userId, limit),
            cancellationToken);

        return Ok(ApiResponse<IReadOnlyList<AuditLogDto>>.SuccessResponse(result));
    }

    [Authorize(Roles = RoleNames.Administrator)]
    [HttpGet("list")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<UserProfileResponse>>>> List(
        [FromQuery] bool? isActive = null,
        [FromQuery] string? search = null,
        CancellationToken cancellationToken = default)
    {
        var result = await _listUsersHandler.Handle(new ListUsersQuery(isActive, search), cancellationToken);
        return Ok(ApiResponse<IReadOnlyList<UserProfileResponse>>.SuccessResponse(result));
    }

    [Authorize(Roles = RoleNames.Administrator)]
    [HttpPost("{userId:guid}/status")]
    public async Task<ActionResult<ApiResponse<UserProfileResponse>>> UpdateStatus(
        Guid userId,
        [FromBody] UpdateUserStatusRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var actorUserId))
            return Unauthorized();

        var result = await _updateStatusHandler.Handle(
            new UpdateUserStatusCommand(actorUserId, userId, request.IsActive),
            cancellationToken);

        return Ok(ApiResponse<UserProfileResponse>.SuccessResponse(result, "User status updated."));
    }

    private bool TryGetUserId(out Guid userId)
    {
        var value = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        return Guid.TryParse(value, out userId) && userId != Guid.Empty;
    }
}
