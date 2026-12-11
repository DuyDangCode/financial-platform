using FinancialPlatform.Application.Features.Account.DTOs;
using FinancialPlatform.Application.Features.Transactions.DTOs;

namespace FinancialPlatform.Application.Features.Dashboard.DTOs;

public record InvestorDashboardResponse(
    string BaseCurrency,
    int TotalPortfolios,
    int ActivePortfolios,
    decimal TotalMarketValue,
    decimal TotalCostBasis,
    decimal TotalUnrealizedPnL,
    decimal TotalRealizedPnL,
    decimal TotalPnL,
    int PendingOrdersCount,
    IReadOnlyList<PortfolioSummaryResponse> Portfolios,
    IReadOnlyList<PositionResponse> TopPositions,
    IReadOnlyList<TransactionResponse> RecentTransactions);
