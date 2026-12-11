namespace FinancialPlatform.Application.Features.Permissions.DTOs;

public record UserPermissionsResponse(
    Guid UserId,
    IReadOnlyList<string> Roles,
    IReadOnlyList<string> Permissions);

public record RolePermissionGroupDto(
    string RoleName,
    IReadOnlyList<string> Permissions);
