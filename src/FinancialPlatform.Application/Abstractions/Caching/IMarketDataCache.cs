using FinancialPlatform.Application.Features.Assets.DTOs;

namespace FinancialPlatform.Application.Abstractions.Caching;

public interface IMarketDataCache
{
    Task<AssetResponse?> GetAssetBySymbolAsync(string symbol, CancellationToken cancellationToken = default);
    Task SetAssetAsync(AssetResponse asset, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<AssetResponse>?> GetAssetListAsync(string? search, string? assetType, string? status, CancellationToken cancellationToken = default);
    Task SetAssetListAsync(string? search, string? assetType, string? status, IReadOnlyList<AssetResponse> assets, CancellationToken cancellationToken = default);
    Task InvalidateAssetAsync(Guid assetId, string symbol, CancellationToken cancellationToken = default);
}
