using FinancialPlatform.Application.Abstractions.Caching;
using FinancialPlatform.Application.Features.Assets.DTOs;
using FinancialPlatform.Domain.Exceptions;
using FinancialPlatform.Domain.Interfaces;

namespace FinancialPlatform.Application.Features.Assets.Queries.GetAssetBySymbol;

public class GetAssetBySymbolQueryHandler
{
    private readonly IAssetRepository _assetRepository;
    private readonly IMarketDataCache _marketDataCache;

    public GetAssetBySymbolQueryHandler(
        IAssetRepository assetRepository,
        IMarketDataCache? marketDataCache = null)
    {
        _assetRepository = assetRepository;
        _marketDataCache = marketDataCache ?? NullMarketDataCache.Instance;
    }

    public async Task<AssetResponse> Handle(
        GetAssetBySymbolQuery query,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(query.Symbol))
        {
            throw new DomainException("Asset symbol is required.");
        }

        var cached = await SafeCache.GetAsync(
            () => _marketDataCache.GetAssetBySymbolAsync(query.Symbol, cancellationToken));
        if (cached is not null)
        {
            return cached;
        }

        var asset = await _assetRepository.GetBySymbolAsync(query.Symbol, cancellationToken);
        if (asset is null)
        {
            throw new DomainException($"Asset '{query.Symbol.Trim().ToUpperInvariant()}' not found.");
        }

        var response = new AssetResponse(
            asset.Id,
            asset.Symbol,
            asset.Name,
            asset.AssetType.ToString(),
            asset.CurrentPrice,
            asset.Currency,
            asset.PriceUpdatedAt,
            asset.Status.ToString());

        await SafeCache.RunAsync(() => _marketDataCache.SetAssetAsync(response, cancellationToken));
        return response;
    }
}
