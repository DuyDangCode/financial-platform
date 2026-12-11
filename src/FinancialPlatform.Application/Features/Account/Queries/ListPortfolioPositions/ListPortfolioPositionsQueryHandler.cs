using FinancialPlatform.Application.Features.Account.DTOs;
using FinancialPlatform.Domain.Exceptions;
using FinancialPlatform.Domain.Interfaces;

namespace FinancialPlatform.Application.Features.Account.Queries.ListPortfolioPositions;

public class ListPortfolioPositionsQueryHandler
{
    private readonly IPortfolioRepository _portfolioRepository;
    private readonly IPositionRepository _positionRepository;
    private readonly IAssetRepository _assetRepository;

    public ListPortfolioPositionsQueryHandler(
        IPortfolioRepository portfolioRepository,
        IPositionRepository positionRepository,
        IAssetRepository assetRepository)
    {
        _portfolioRepository = portfolioRepository;
        _positionRepository = positionRepository;
        _assetRepository = assetRepository;
    }

    public async Task<IReadOnlyList<PositionResponse>> Handle(
        ListPortfolioPositionsQuery query,
        CancellationToken cancellationToken = default)
    {
        var portfolio = await _portfolioRepository.GetByIdAsync(query.PortfolioId, cancellationToken);
        if (portfolio is null || portfolio.UserId != query.UserId)
        {
            throw new DomainException("Portfolio not found.");
        }

        var positions = await _positionRepository.GetByPortfolioIdAsync(
            portfolio.Id,
            query.IncludeClosed,
            cancellationToken);

        var assets = await _assetRepository.GetByIdsAsync(positions.Select(p => p.AssetId), cancellationToken);
        var assetsById = assets.ToDictionary(a => a.Id);

        return positions
            .Select(p => PortfolioValuationCalculator.ToPositionResponse(p, assetsById.GetValueOrDefault(p.AssetId)))
            .OrderByDescending(p => p.MarketValue)
            .ThenBy(p => p.Symbol)
            .ToList();
    }
}
