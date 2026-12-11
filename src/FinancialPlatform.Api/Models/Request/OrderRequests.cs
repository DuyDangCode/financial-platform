namespace FinancialPlatform.Api.Models.Request;

public record PlaceOrderRequest(
    Guid PortfolioId,
    string Symbol,
    string Side,
    string OrderType,
    decimal Quantity,
    decimal? LimitPrice = null,
    bool AutoExecute = true);
