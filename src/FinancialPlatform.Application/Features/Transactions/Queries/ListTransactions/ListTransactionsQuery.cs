namespace FinancialPlatform.Application.Features.Transactions.Queries.ListTransactions;

public record ListTransactionsQuery(
    Guid UserId,
    Guid PortfolioId,
    string? Symbol = null,
    string? Side = null,
    Guid? OrderId = null,
    DateTime? From = null,
    DateTime? To = null);
