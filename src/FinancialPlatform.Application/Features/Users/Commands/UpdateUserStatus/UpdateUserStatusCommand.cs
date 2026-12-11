namespace FinancialPlatform.Application.Features.Users.Commands.UpdateUserStatus;

public record UpdateUserStatusCommand(Guid ActorUserId, Guid TargetUserId, bool IsActive);
