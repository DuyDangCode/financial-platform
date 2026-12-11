namespace FinancialPlatform.Application.Features.Roles.Commands.AssignRole;

public record AssignRoleCommand(Guid ActorUserId, Guid TargetUserId, string RoleName);
