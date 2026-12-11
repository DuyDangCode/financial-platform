namespace FinancialPlatform.Api.Models.Request;

public record CreateRoleRequest(string Name);

public record AssignRoleRequest(Guid UserId, string RoleName);

public record RevokeRoleRequest(Guid UserId, string RoleName);
