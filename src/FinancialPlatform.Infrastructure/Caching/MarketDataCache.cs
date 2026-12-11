using System.Text.Json;
using FinancialPlatform.Application.Abstractions.Caching;
using FinancialPlatform.Application.Features.Assets.DTOs;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace FinancialPlatform.Infrastructure.Caching;

public sealed class MarketDataCache : IMarketDataCache
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly ICacheStore _cacheStore;
    private readonly CacheOptions _options;
    private readonly ILogger<MarketDataCache> _logger;

    public MarketDataCache(
        ICacheStore cacheStore,
        IOptions<CacheOptions> options,
        ILogger<MarketDataCache> logger)
    {
        _cacheStore = cacheStore;
        _options = options.Value;
        _logger = logger;
    }

    public async Task<AssetResponse?> GetAssetBySymbolAsync(string symbol, CancellationToken cancellationToken = default)
    {
        if (!_options.Enabled || string.IsNullOrWhiteSpace(symbol))
        {
            return null;
        }

        try
        {
            var json = await _cacheStore.GetStringAsync(SymbolKey(symbol), cancellationToken);
            return string.IsNullOrEmpty(json)
                ? null
                : JsonSerializer.Deserialize<AssetResponse>(json, JsonOptions);
        }
        catch (OperationCanceledException) { throw; }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed reading asset cache for symbol {Symbol}.", symbol);
            return null;
        }
    }

    public async Task SetAssetAsync(AssetResponse asset, CancellationToken cancellationToken = default)
    {
        if (!_options.Enabled)
        {
            return;
        }

        try
        {
            var json = JsonSerializer.Serialize(asset, JsonOptions);
            await _cacheStore.SetStringAsync(
                SymbolKey(asset.Symbol),
                json,
                TimeSpan.FromSeconds(Math.Max(1, _options.AssetPriceTtlSeconds)),
                cancellationToken);
        }
        catch (OperationCanceledException) { throw; }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed writing asset cache for symbol {Symbol}.", asset.Symbol);
        }
    }

    public async Task<IReadOnlyList<AssetResponse>?> GetAssetListAsync(
        string? search,
        string? assetType,
        string? status,
        CancellationToken cancellationToken = default)
    {
        if (!_options.Enabled)
        {
            return null;
        }

        try
        {
            var ver = await GetListVersionAsync(cancellationToken);
            var key = ListKey(ver, search, assetType, status);
            var json = await _cacheStore.GetStringAsync(key, cancellationToken);
            return string.IsNullOrEmpty(json)
                ? null
                : JsonSerializer.Deserialize<List<AssetResponse>>(json, JsonOptions);
        }
        catch (OperationCanceledException) { throw; }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed reading asset list cache.");
            return null;
        }
    }

    public async Task SetAssetListAsync(
        string? search,
        string? assetType,
        string? status,
        IReadOnlyList<AssetResponse> assets,
        CancellationToken cancellationToken = default)
    {
        if (!_options.Enabled)
        {
            return;
        }

        try
        {
            var ver = await GetListVersionAsync(cancellationToken);
            var key = ListKey(ver, search, assetType, status);
            var json = JsonSerializer.Serialize(assets, JsonOptions);
            await _cacheStore.SetStringAsync(
                key,
                json,
                TimeSpan.FromSeconds(Math.Max(1, _options.AssetPriceTtlSeconds)),
                cancellationToken);
        }
        catch (OperationCanceledException) { throw; }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed writing asset list cache.");
        }
    }

    public async Task InvalidateAssetAsync(Guid assetId, string symbol, CancellationToken cancellationToken = default)
    {
        if (!_options.Enabled)
        {
            return;
        }

        try
        {
            await _cacheStore.RemoveAsync(SymbolKey(symbol), cancellationToken);
            await _cacheStore.SetStringAsync(
                ListVersionKey(),
                Guid.NewGuid().ToString("N"),
                TimeSpan.FromSeconds(Math.Max(60, _options.VersionKeyTtlSeconds)),
                cancellationToken);
        }
        catch (OperationCanceledException) { throw; }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed invalidating asset cache for {Symbol}.", symbol);
        }
    }

    private async Task<string> GetListVersionAsync(CancellationToken cancellationToken)
    {
        var ver = await _cacheStore.GetStringAsync(ListVersionKey(), cancellationToken);
        return string.IsNullOrEmpty(ver) ? "0" : ver;
    }

    private string SymbolKey(string symbol)
        => $"{_options.KeyPrefix}asset:sym:{symbol.Trim().ToUpperInvariant()}";

    private string ListVersionKey()
        => $"{_options.KeyPrefix}asset:list:ver";

    private string ListKey(string version, string? search, string? assetType, string? status)
    {
        var normSearch = string.IsNullOrWhiteSpace(search) ? "_" : search.Trim().ToUpperInvariant();
        var normType = string.IsNullOrWhiteSpace(assetType) ? "_" : assetType.Trim().ToUpperInvariant();
        var normStatus = string.IsNullOrWhiteSpace(status) ? "_" : status.Trim().ToUpperInvariant();
        return $"{_options.KeyPrefix}asset:list:v{version}:s={normSearch}:t={normType}:st={normStatus}";
    }
}
