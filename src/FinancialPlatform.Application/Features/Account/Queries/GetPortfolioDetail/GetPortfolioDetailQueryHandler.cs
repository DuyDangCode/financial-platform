using FinancialPlatform.Application.Abstractions.Caching;
using FinancialPlatform.Application.Features.Account.DTOs;
using FinancialPlatform.Domain.Exceptions;
using FinancialPlatform.Domain.Interfaces;

namespace FinancialPlatform.Application.Features.Account.Queries.GetPortfolioDetail;

public class GetPortfolioDetailQueryHandler
{
    private readonly IPortfolioRepository _portfolioRepository;
    private readonly IPositionRepository _positionRepository;
    private readonly IAssetRepository _assetRepository;
    private readonly IPortfolioSummaryCache _portfolioSummaryCache;

    public GetPortfolioDetailQueryHandler(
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

    public async Task<PortfolioDetailResponse> Handle(
        GetPortfolioDetailQuery query,
        CancellationToken cancellationToken = default)
    {
        var cached = await SafeCache.GetAsync(
            () => _portfolioSummaryCache.GetPortfolioDetailAsync(query.UserId, query.PortfolioId, cancellationToken));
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

        var openPositionDtos = allPositions
            .Where(p => !p.IsClosed)
            .Select(p => PortfolioValuationCalculator.ToPositionResponse(p, assetsById.GetValueOrDefault(p.AssetId)))
            .OrderByDescending(p => p.MarketValue)
            .ToList();

        var marketValue = openPositionDtos.Sum(p => p.MarketValue);
        var costBasis = openPositionDtos.Sum(p => p.CostBasis);
        var unrealizedPnL = openPositionDtos.Sum(p => p.UnrealizedPnL);
        var realizedPnL = allPositions.Sum(p => p.RealizedPnL);
        var totalPnL = unrealizedPnL + realizedPnL;

        var response = new PortfolioDetailResponse(
            portfolio.Id,
            portfolio.Name,
            portfolio.BaseCurrency,
            portfolio.Status.ToString(),
            portfolio.Notes,
            marketValue,
            costBasis,
            unrealizedPnL,
            realizedPnL,
            totalPnL,
            openPositionDtos,
            portfolio.CreatedAt,
            portfolio.UpdatedAt);

        await SafeCache.RunAsync(
            () => _portfolioSummaryCache.SetPortfolioDetailAsync(query.UserId, query.PortfolioId, response, cancellationToken));

        return response;
    }
}
