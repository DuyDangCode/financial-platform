namespace FinancialPlatform.Application.Features.Roles.Commands.RevokeRole;

public record RevokeRoleCommand(Guid ActorUserId, Guid TargetUserId, string RoleName);
