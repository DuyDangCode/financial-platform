namespace FinancialPlatform.Application.Features.Orders.Queries.ListOrders;

public record ListOrdersQuery(
    Guid UserId,
    Guid PortfolioId,
    string? Status = null,
    string? Symbol = null,
    string? Side = null,
    DateTime? From = null,
    DateTime? To = null);
