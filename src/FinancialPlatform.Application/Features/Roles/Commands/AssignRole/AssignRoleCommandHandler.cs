using FinancialPlatform.Application.Features.Roles.DTOs;
using FinancialPlatform.Domain.Entities;
using FinancialPlatform.Domain.Exceptions;
using FinancialPlatform.Domain.Interfaces;

namespace FinancialPlatform.Application.Features.Roles.Commands.AssignRole;

public sealed class AssignRoleCommandHandler
{
    private readonly IUserRepository _userRepository;
    private readonly IRoleRepository _roleRepository;
    private readonly IAuditLogRepository _auditLogRepository;

    public AssignRoleCommandHandler(
        IUserRepository userRepository,
        IRoleRepository roleRepository,
        IAuditLogRepository auditLogRepository)
    {
        _userRepository = userRepository;
        _roleRepository = roleRepository;
        _auditLogRepository = auditLogRepository;
    }

    public async Task<UserRoleResponse> Handle(
        AssignRoleCommand command,
        CancellationToken cancellationToken = default)
    {
        var user = await _userRepository.GetByIdAsync(command.TargetUserId, cancellationToken)
            ?? throw new DomainException("User not found.");

        if (string.IsNullOrWhiteSpace(command.RoleName))
            throw new DomainException("Role name is required.");

        var role = await _roleRepository.GetByNameAsync(command.RoleName, cancellationToken)
            ?? throw new DomainException($"Role '{command.RoleName.Trim()}' not found.");

        var existing = await _roleRepository.GetUserRoleAsync(user.Id, role.Id, cancellationToken);
        if (existing is not null)
        {
            return new UserRoleResponse(user.Id, role.Id, role.Name, existing.AssignedAt);
        }

        var userRole = UserRole.Create(user.Id, role.Id);
        await _roleRepository.AssignRoleAsync(userRole, cancellationToken);

        await _auditLogRepository.AddAsync(
            AuditLog.Create(
                action: "USER_ROLE_ASSIGNED",
                actorUserId: command.ActorUserId,
                entityType: "User",
                entityId: user.Id.ToString(),
                details: $"{{\"role\":\"{role.Name}\"}}"),
            cancellationToken);

        return new UserRoleResponse(user.Id, role.Id, role.Name, userRole.AssignedAt);
    }
}
