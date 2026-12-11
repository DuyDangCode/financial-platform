namespace FinancialPlatform.Application.Features.Roles.DTOs;

public record RoleResponse(
    Guid Id,
    string Name,
    DateTime CreatedAt);

public record UserRoleResponse(
    Guid UserId,
    Guid RoleId,
    string RoleName,
    DateTime AssignedAt);
