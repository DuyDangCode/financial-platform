namespace FinancialPlatform.Application.Features.Account.Commands.CreatePortfolio;

public record CreatePortfolioCommand(
    Guid UserId,
    string Name,
    string BaseCurrency = "USD",
    string? Notes = null);
