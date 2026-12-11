using FinancialPlatform.Application.Features.Account.DTOs;
using FinancialPlatform.Application.Features.Dashboard.DTOs;

namespace FinancialPlatform.Application.Abstractions.Caching;

public interface IPortfolioSummaryCache
{
    Task<IReadOnlyList<PortfolioSummaryResponse>?> GetPortfoliosAsync(Guid userId, CancellationToken cancellationToken = default);
    Task SetPortfoliosAsync(Guid userId, IReadOnlyList<PortfolioSummaryResponse> summaries, CancellationToken cancellationToken = default);
    Task<PortfolioDetailResponse?> GetPortfolioDetailAsync(Guid userId, Guid portfolioId, CancellationToken cancellationToken = default);
    Task SetPortfolioDetailAsync(Guid userId, Guid portfolioId, PortfolioDetailResponse detail, CancellationToken cancellationToken = default);
    Task<PortfolioPerformanceResponse?> GetPortfolioPerformanceAsync(Guid userId, Guid portfolioId, CancellationToken cancellationToken = default);
    Task SetPortfolioPerformanceAsync(Guid userId, Guid portfolioId, PortfolioPerformanceResponse performance, CancellationToken cancellationToken = default);
    Task<InvestorDashboardResponse?> GetDashboardAsync(Guid userId, CancellationToken cancellationToken = default);
    Task SetDashboardAsync(Guid userId, InvestorDashboardResponse dashboard, CancellationToken cancellationToken = default);
    Task InvalidateUserAsync(Guid userId, Guid? portfolioId = null, CancellationToken cancellationToken = default);
    Task InvalidateAllOnMarketPriceChangeAsync(CancellationToken cancellationToken = default);
}
