using FinancialPlatform.Application.Features.Users.DTOs;
using FinancialPlatform.Domain.Entities;
using FinancialPlatform.Domain.Exceptions;
using FinancialPlatform.Domain.Interfaces;

namespace FinancialPlatform.Application.Features.Users.Commands.UpdateUserStatus;

public sealed class UpdateUserStatusCommandHandler
{
    private readonly IUserRepository _userRepository;
    private readonly IRoleRepository _roleRepository;
    private readonly IRefreshTokenRepository _refreshTokenRepository;
    private readonly IAuditLogRepository _auditLogRepository;

    public UpdateUserStatusCommandHandler(
        IUserRepository userRepository,
        IRoleRepository roleRepository,
        IRefreshTokenRepository refreshTokenRepository,
        IAuditLogRepository auditLogRepository)
    {
        _userRepository = userRepository;
        _roleRepository = roleRepository;
        _refreshTokenRepository = refreshTokenRepository;
        _auditLogRepository = auditLogRepository;
    }

    public async Task<UserProfileResponse> Handle(
        UpdateUserStatusCommand command,
        CancellationToken cancellationToken = default)
    {
        if (command.ActorUserId == command.TargetUserId && !command.IsActive)
            throw new DomainException("Administrators cannot disable their own account.");

        var user = await _userRepository.GetByIdAsync(command.TargetUserId, cancellationToken)
            ?? throw new DomainException("User not found.");

        if (command.IsActive)
        {
            user.Activate();
        }
        else
        {
            user.Deactivate();
        }

        await _userRepository.UpdateAsync(user, cancellationToken);

        if (!command.IsActive)
        {
            await _refreshTokenRepository.RevokeAllForUserAsync(user.Id, cancellationToken);
        }

        await _auditLogRepository.AddAsync(
            AuditLog.Create(
                action: "USER_STATUS_CHANGED",
                actorUserId: command.ActorUserId,
                entityType: "User",
                entityId: user.Id.ToString(),
                details: $"{{\"isActive\":{command.IsActive.ToString().ToLowerInvariant()}}}"),
            cancellationToken);

        var roles = await _roleRepository.GetRolesForUserAsync(user.Id, cancellationToken);

        return new UserProfileResponse(
            user.Id,
            user.UserName,
            user.Email,
            user.FirstName,
            user.LastName,
            user.DisplayName,
            user.PhoneNumber,
            user.IsActive,
            roles.Select(r => r.Name).ToList(),
            user.CreatedAt);
    }
}
