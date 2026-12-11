namespace FinancialPlatform.Application.Features.Account.Queries.ListPortfolioPositions;

public record ListPortfolioPositionsQuery(Guid UserId, Guid PortfolioId, bool IncludeClosed = false);
