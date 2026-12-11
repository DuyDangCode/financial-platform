using FinancialPlatform.Application.Abstractions.Caching;
using FinancialPlatform.Application.Features.Assets.DTOs;
using FinancialPlatform.Domain.Enums;
using FinancialPlatform.Domain.Exceptions;
using FinancialPlatform.Domain.Interfaces;

namespace FinancialPlatform.Application.Features.Assets.Queries.ListAssets;

public class ListAssetsQueryHandler
{
    private readonly IAssetRepository _assetRepository;
    private readonly IMarketDataCache _marketDataCache;

    public ListAssetsQueryHandler(
        IAssetRepository assetRepository,
        IMarketDataCache? marketDataCache = null)
    {
        _assetRepository = assetRepository;
        _marketDataCache = marketDataCache ?? NullMarketDataCache.Instance;
    }

    public async Task<IReadOnlyList<AssetResponse>> Handle(
        ListAssetsQuery query,
        CancellationToken cancellationToken = default)
    {
        AssetType? parsedType = null;
        if (!string.IsNullOrWhiteSpace(query.AssetType))
        {
            if (!Enum.TryParse<AssetType>(query.AssetType.Trim(), ignoreCase: true, out var t))
            {
                throw new DomainException("AssetType must be STOCK or ETF.");
            }
            parsedType = t;
        }

        AssetStatus? parsedStatus = null;
        if (!string.IsNullOrWhiteSpace(query.Status))
        {
            if (!Enum.TryParse<AssetStatus>(query.Status.Trim(), ignoreCase: true, out var s))
            {
                throw new DomainException("Status must be ACTIVE or INACTIVE.");
            }
            parsedStatus = s;
        }

        var typeKey = parsedType?.ToString();
        var statusKey = parsedStatus?.ToString();

        var cached = await SafeCache.GetAsync(
            () => _marketDataCache.GetAssetListAsync(query.Search, typeKey, statusKey, cancellationToken));
        if (cached is not null)
        {
            return cached;
        }

        var assets = await _assetRepository.ListAsync(
            query.Search,
            parsedType,
            parsedStatus,
            cancellationToken);

        var response = assets.Select(a => new AssetResponse(
            a.Id,
            a.Symbol,
            a.Name,
            a.AssetType.ToString(),
            a.CurrentPrice,
            a.Currency,
            a.PriceUpdatedAt,
            a.Status.ToString())).ToList();

        await SafeCache.RunAsync(
            () => _marketDataCache.SetAssetListAsync(query.Search, typeKey, statusKey, response, cancellationToken));

        return response;
    }
}
