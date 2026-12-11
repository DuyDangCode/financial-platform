namespace FinancialPlatform.Application.Features.Account.Commands.UpdatePortfolio;

public record UpdatePortfolioCommand(
    Guid UserId,
    Guid PortfolioId,
    string Name,
    string? Notes);
