namespace FinancialPlatform.Application.Features.Account.Commands.UpdatePortfolioStatus;

public record UpdatePortfolioStatusCommand(
    Guid UserId,
    Guid PortfolioId,
    string Status);
