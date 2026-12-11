using FinancialPlatform.Application.Abstractions.Caching;
using FinancialPlatform.Application.Features.Account.DTOs;
using FinancialPlatform.Domain.Interfaces;

namespace FinancialPlatform.Application.Features.Account.Queries.ListPortfolios;

public class ListPortfoliosQueryHandler
{
    private readonly IPortfolioRepository _portfolioRepository;
    private readonly IPositionRepository _positionRepository;
    private readonly IAssetRepository _assetRepository;
    private readonly IPortfolioSummaryCache _portfolioSummaryCache;

    public ListPortfoliosQueryHandler(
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

    public async Task<IReadOnlyList<PortfolioSummaryResponse>> Handle(
        ListPortfoliosQuery query,
        CancellationToken cancellationToken = default)
    {
        var cached = await SafeCache.GetAsync(
            () => _portfolioSummaryCache.GetPortfoliosAsync(query.UserId, cancellationToken));
        if (cached is not null)
        {
            return cached;
        }

        var portfolios = await _portfolioRepository.GetByUserIdAsync(query.UserId, cancellationToken);
        if (portfolios.Count == 0)
        {
            var empty = Array.Empty<PortfolioSummaryResponse>();
            await SafeCache.RunAsync(() => _portfolioSummaryCache.SetPortfoliosAsync(query.UserId, empty, cancellationToken));
            return empty;
        }

        var positions = await _positionRepository.GetByPortfolioIdsAsync(
            portfolios.Select(p => p.Id),
            includeClosed: true,
            cancellationToken);

        var assets = await _assetRepository.GetByIdsAsync(positions.Select(p => p.AssetId), cancellationToken);
        var assetsById = assets.ToDictionary(a => a.Id);
        var positionsByPortfolio = positions.GroupBy(p => p.PortfolioId)
            .ToDictionary(g => g.Key, g => (IReadOnlyList<Domain.Entities.Position>)g.ToList());

        var result = portfolios.Select(p =>
        {
            var portfolioPositions = positionsByPortfolio.TryGetValue(p.Id, out var list)
                ? list
                : Array.Empty<Domain.Entities.Position>();
            return PortfolioValuationCalculator.ToSummaryResponse(p, portfolioPositions, assetsById);
        }).ToList();

        await SafeCache.RunAsync(() => _portfolioSummaryCache.SetPortfoliosAsync(query.UserId, result, cancellationToken));
        return result;
    }
}
