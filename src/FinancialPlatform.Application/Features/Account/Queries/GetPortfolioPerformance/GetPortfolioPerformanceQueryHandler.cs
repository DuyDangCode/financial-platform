using FinancialPlatform.Application.Abstractions.Caching;
using FinancialPlatform.Application.Features.Account.DTOs;
using FinancialPlatform.Domain.Exceptions;
using FinancialPlatform.Domain.Interfaces;

namespace FinancialPlatform.Application.Features.Account.Queries.GetPortfolioPerformance;

public class GetPortfolioPerformanceQueryHandler
{
    private readonly IPortfolioRepository _portfolioRepository;
    private readonly IPositionRepository _positionRepository;
    private readonly IAssetRepository _assetRepository;
    private readonly IPortfolioSummaryCache _portfolioSummaryCache;

    public GetPortfolioPerformanceQueryHandler(
        IPortfolioRepository portfolioRepository,
        IPositionRepository positionRepository,
        IAssetRepository assetRepository,
        IPortfolioSummaryCache? portfolioSummaryCache = null)
    {
        _portfolioRepository = portfolioRepository;
        _positionRepository = positionRepository;
        _assetRepository = assetRepository;
        _portfolioSummaryCache = portfolioSummaryCache ?? NullPortfolioSummaryCache.Instance;
    }

    public async Task<PortfolioPerformanceResponse> Handle(
        GetPortfolioPerformanceQuery query,
        CancellationToken cancellationToken = default)
    {
        var cached = await SafeCache.GetAsync(
            () => _portfolioSummaryCache.GetPortfolioPerformanceAsync(query.UserId, query.PortfolioId, cancellationToken));
        if (cached is not null)
        {
            return cached;
        }

        var portfolio = await _portfolioRepository.GetByIdAsync(query.PortfolioId, cancellationToken);
        if (portfolio is null || portfolio.UserId != query.UserId)
        {
            throw new DomainException("Portfolio not found.");
        }

        var allPositions = await _positionRepository.GetByPortfolioIdAsync(portfolio.Id, includeClosed: true, cancellationToken);
        var assets = await _assetRepository.GetByIdsAsync(allPositions.Select(p => p.AssetId), cancellationToken);
        var assetsById = assets.ToDictionary(a => a.Id);

        var openDtos = allPositions
            .Where(p => !p.IsClosed)
            .Select(p => PortfolioValuationCalculator.ToPositionResponse(p, assetsById.GetValueOrDefault(p.AssetId)))
            .ToList();

        var totalMarketValue = openDtos.Sum(p => p.MarketValue);
        var totalCostBasis = openDtos.Sum(p => p.CostBasis);
        var unrealizedPnL = openDtos.Sum(p => p.UnrealizedPnL);
        var unrealizedPnLPercent = totalCostBasis > 0m
            ? Math.Round((unrealizedPnL / totalCostBasis) * 100m, 2)
            : 0m;
        var realizedPnL = allPositions.Sum(p => p.RealizedPnL);
        var totalPnL = unrealizedPnL + realizedPnL;

        var allocations = openDtos
            .OrderByDescending(p => p.MarketValue)
            .Select(p => new AllocationItemDto(
                p.Symbol,
                p.MarketValue,
                totalMarketValue > 0m ? Math.Round((p.MarketValue / totalMarketValue) * 100m, 2) : 0m,
                p.UnrealizedPnL))
            .ToList();

        var response = new PortfolioPerformanceResponse(
            portfolio.Id,
            portfolio.BaseCurrency,
            totalMarketValue,
            totalCostBasis,
            unrealizedPnL,
            unrealizedPnLPercent,
            realizedPnL,
            totalPnL,
            openDtos.Count,
            DateTime.UtcNow,
            allocations);

        await SafeCache.RunAsync(
            () => _portfolioSummaryCache.SetPortfolioPerformanceAsync(query.UserId, query.PortfolioId, response, cancellationToken));

        return response;
    }
}
