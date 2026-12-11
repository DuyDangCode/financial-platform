using FinancialPlatform.Application.Abstractions.Caching;
using FinancialPlatform.Application.Features.Account;
using FinancialPlatform.Application.Features.Account.DTOs;
using FinancialPlatform.Application.Features.Dashboard.DTOs;
using FinancialPlatform.Application.Features.Transactions.DTOs;
using FinancialPlatform.Domain.Enums;
using FinancialPlatform.Domain.Interfaces;

namespace FinancialPlatform.Application.Features.Dashboard.Queries.GetInvestorDashboard;

public class GetInvestorDashboardQueryHandler
{
    private readonly IPortfolioRepository _portfolioRepository;
    private readonly IPositionRepository _positionRepository;
    private readonly IOrderRepository _orderRepository;
    private readonly ITransactionRepository _transactionRepository;
    private readonly IAssetRepository _assetRepository;
    private readonly IPortfolioSummaryCache _portfolioSummaryCache;

    public GetInvestorDashboardQueryHandler(
        IPortfolioRepository portfolioRepository,
        IPositionRepository positionRepository,
        IOrderRepository orderRepository,
        ITransactionRepository transactionRepository,
        IAssetRepository assetRepository,
        IPortfolioSummaryCache? portfolioSummaryCache = null)
    {
        _portfolioRepository = portfolioRepository;
        _positionRepository = positionRepository;
        _orderRepository = orderRepository;
        _transactionRepository = transactionRepository;
        _assetRepository = assetRepository;
        _portfolioSummaryCache = portfolioSummaryCache ?? NullPortfolioSummaryCache.Instance;
    }

    public async Task<InvestorDashboardResponse> Handle(
        GetInvestorDashboardQuery query,
        CancellationToken cancellationToken = default)
    {
        var cached = await SafeCache.GetAsync(
            () => _portfolioSummaryCache.GetDashboardAsync(query.UserId, cancellationToken));
        if (cached is not null)
        {
            return cached;
        }

        var portfolios = await _portfolioRepository.GetByUserIdAsync(query.UserId, cancellationToken);
        if (portfolios.Count == 0)
        {
            var emptyDashboard = new InvestorDashboardResponse(
                "USD",
                0,
                0,
                0m,
                0m,
                0m,
                0m,
                0m,
                0,
                Array.Empty<PortfolioSummaryResponse>(),
                Array.Empty<PositionResponse>(),
                Array.Empty<TransactionResponse>());

            await SafeCache.RunAsync(() => _portfolioSummaryCache.SetDashboardAsync(query.UserId, emptyDashboard, cancellationToken));
            return emptyDashboard;
        }

        var portfolioIds = portfolios.Select(p => p.Id).ToList();
        var allPositions = await _positionRepository.GetByPortfolioIdsAsync(portfolioIds, includeClosed: true, cancellationToken);
        var pendingOrdersCount = await _orderRepository.CountPendingByPortfolioIdsAsync(portfolioIds, cancellationToken);
        var recentTransactions = await _transactionRepository.GetRecentByPortfolioIdsAsync(portfolioIds, 10, cancellationToken);

        var assetIds = allPositions.Select(p => p.AssetId)
            .Concat(recentTransactions.Select(t => t.AssetId))
            .Distinct()
            .ToList();

        var assets = await _assetRepository.GetByIdsAsync(assetIds, cancellationToken);
        var assetsById = assets.ToDictionary(a => a.Id);

        var positionsByPortfolio = allPositions
            .GroupBy(p => p.PortfolioId)
            .ToDictionary(g => g.Key, g => (IReadOnlyList<Domain.Entities.Position>)g.ToList());

        var portfolioSummaries = portfolios.Select(p =>
        {
            var pPositions = positionsByPortfolio.TryGetValue(p.Id, out var list)
                ? list
                : Array.Empty<Domain.Entities.Position>();
            return PortfolioValuationCalculator.ToSummaryResponse(p, pPositions, assetsById);
        }).ToList();

        var openPositionDtos = allPositions
            .Where(p => !p.IsClosed)
            .Select(p => PortfolioValuationCalculator.ToPositionResponse(p, assetsById.GetValueOrDefault(p.AssetId)))
            .ToList();

        var totalMarketValue = openPositionDtos.Sum(p => p.MarketValue);
        var totalCostBasis = openPositionDtos.Sum(p => p.CostBasis);
        var totalUnrealizedPnL = openPositionDtos.Sum(p => p.UnrealizedPnL);
        var totalRealizedPnL = allPositions.Sum(p => p.RealizedPnL);
        var totalPnL = totalUnrealizedPnL + totalRealizedPnL;

        var topPositions = openPositionDtos
            .OrderByDescending(p => p.MarketValue)
            .Take(5)
            .ToList();

        var recentTxDtos = recentTransactions
            .Select(t => TransactionResponse.FromEntity(t, assetsById.GetValueOrDefault(t.AssetId)))
            .ToList();

        var response = new InvestorDashboardResponse(
            "USD",
            portfolios.Count,
            portfolios.Count(p => p.Status == PortfolioStatus.ACTIVE),
            totalMarketValue,
            totalCostBasis,
            totalUnrealizedPnL,
            totalRealizedPnL,
            totalPnL,
            pendingOrdersCount,
            portfolioSummaries,
            topPositions,
            recentTxDtos);

        await SafeCache.RunAsync(() => _portfolioSummaryCache.SetDashboardAsync(query.UserId, response, cancellationToken));
        return response;
    }
}
