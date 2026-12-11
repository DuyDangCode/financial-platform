using FinancialPlatform.Application.Features.Authentication.DTOs;
using FinancialPlatform.Domain.Entities;
using FinancialPlatform.Domain.Exceptions;
using FinancialPlatform.Domain.Interfaces;

namespace FinancialPlatform.Application.Features.Roles.Commands.RevokeRole;

public sealed class RevokeRoleCommandHandler
{
    private readonly IUserRepository _userRepository;
    private readonly IRoleRepository _roleRepository;
    private readonly IAuditLogRepository _auditLogRepository;

    public RevokeRoleCommandHandler(
        IUserRepository userRepository,
        IRoleRepository roleRepository,
        IAuditLogRepository auditLogRepository)
    {
        _userRepository = userRepository;
        _roleRepository = roleRepository;
        _auditLogRepository = auditLogRepository;
    }

    public async Task<MessageResponse> Handle(
        RevokeRoleCommand command,
        CancellationToken cancellationToken = default)
    {
        var user = await _userRepository.GetByIdAsync(command.TargetUserId, cancellationToken)
            ?? throw new DomainException("User not found.");

        if (string.IsNullOrWhiteSpace(command.RoleName))
            throw new DomainException("Role name is required.");

        var role = await _roleRepository.GetByNameAsync(command.RoleName, cancellationToken)
            ?? throw new DomainException($"Role '{command.RoleName.Trim()}' not found.");

        var existing = await _roleRepository.GetUserRoleAsync(user.Id, role.Id, cancellationToken)
            ?? throw new DomainException($"User does not have role '{role.Name}'.");

        var currentRoles = await _roleRepository.GetRolesForUserAsync(user.Id, cancellationToken);
        if (currentRoles.Count <= 1)
            throw new DomainException("Cannot remove the user's last role.");

        await _roleRepository.RevokeRoleAsync(existing, cancellationToken);

        await _auditLogRepository.AddAsync(
            AuditLog.Create(
                action: "USER_ROLE_REVOKED",
                actorUserId: command.ActorUserId,
                entityType: "User",
                entityId: user.Id.ToString(),
                details: $"{{\"role\":\"{role.Name}\"}}"),
            cancellationToken);

        return new MessageResponse("Role revoked.");
    }
}
