namespace FinancialPlatform.Api.Models.Request;

public record CreatePortfolioRequest(
    string Name,
    string BaseCurrency = "USD",
    string? Notes = null);

public record UpdatePortfolioRequest(
    string Name,
    string? Notes = null);

public record UpdatePortfolioStatusRequest(
    string Status);
