namespace FinancialPlatform.Application.Features.Orders.Commands.CancelOrder;

public record CancelOrderCommand(Guid UserId, Guid OrderId);
