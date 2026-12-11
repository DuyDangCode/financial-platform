namespace FinancialPlatform.Application.Features.Orders.Commands.ExecuteOrder;

public record ExecuteOrderCommand(Guid UserId, Guid OrderId);
