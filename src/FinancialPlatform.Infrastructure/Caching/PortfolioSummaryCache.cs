using System.Text.Json;
using FinancialPlatform.Application.Abstractions.Caching;
using FinancialPlatform.Application.Features.Account.DTOs;
using FinancialPlatform.Application.Features.Dashboard.DTOs;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace FinancialPlatform.Infrastructure.Caching;

public sealed class PortfolioSummaryCache : IPortfolioSummaryCache
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly ICacheStore _cacheStore;
    private readonly CacheOptions _options;
    private readonly ILogger<PortfolioSummaryCache> _logger;

    public PortfolioSummaryCache(
        ICacheStore cacheStore,
        IOptions<CacheOptions> options,
        ILogger<PortfolioSummaryCache> logger)
    {
        _cacheStore = cacheStore;
        _options = options.Value;
        _logger = logger;
    }

    public Task<IReadOnlyList<PortfolioSummaryResponse>?> GetPortfoliosAsync(Guid userId, CancellationToken cancellationToken = default)
        => GetAsync<IReadOnlyList<PortfolioSummaryResponse>>(
            (mVer, uVer) => $"{_options.KeyPrefix}m{mVer}:u{uVer}:user:{userId}:portfolios",
            userId,
            cancellationToken);

    public Task SetPortfoliosAsync(Guid userId, IReadOnlyList<PortfolioSummaryResponse> summaries, CancellationToken cancellationToken = default)
        => SetAsync(
            (mVer, uVer) => $"{_options.KeyPrefix}m{mVer}:u{uVer}:user:{userId}:portfolios",
            userId,
            summaries,
            cancellationToken);

    public Task<PortfolioDetailResponse?> GetPortfolioDetailAsync(Guid userId, Guid portfolioId, CancellationToken cancellationToken = default)
        => GetAsync<PortfolioDetailResponse>(
            (mVer, uVer) => $"{_options.KeyPrefix}m{mVer}:u{uVer}:user:{userId}:portfolio:{portfolioId}:detail",
            userId,
            cancellationToken);

    public Task SetPortfolioDetailAsync(Guid userId, Guid portfolioId, PortfolioDetailResponse detail, CancellationToken cancellationToken = default)
        => SetAsync(
            (mVer, uVer) => $"{_options.KeyPrefix}m{mVer}:u{uVer}:user:{userId}:portfolio:{portfolioId}:detail",
            userId,
            detail,
            cancellationToken);

    public Task<PortfolioPerformanceResponse?> GetPortfolioPerformanceAsync(Guid userId, Guid portfolioId, CancellationToken cancellationToken = default)
        => GetAsync<PortfolioPerformanceResponse>(
            (mVer, uVer) => $"{_options.KeyPrefix}m{mVer}:u{uVer}:user:{userId}:portfolio:{portfolioId}:perf",
            userId,
            cancellationToken);

    public Task SetPortfolioPerformanceAsync(Guid userId, Guid portfolioId, PortfolioPerformanceResponse performance, CancellationToken cancellationToken = default)
        => SetAsync(
            (mVer, uVer) => $"{_options.KeyPrefix}m{mVer}:u{uVer}:user:{userId}:portfolio:{portfolioId}:perf",
            userId,
            performance,
            cancellationToken);

    public Task<InvestorDashboardResponse?> GetDashboardAsync(Guid userId, CancellationToken cancellationToken = default)
        => GetAsync<InvestorDashboardResponse>(
            (mVer, uVer) => $"{_options.KeyPrefix}m{mVer}:u{uVer}:user:{userId}:dashboard",
            userId,
            cancellationToken);

    public Task SetDashboardAsync(Guid userId, InvestorDashboardResponse dashboard, CancellationToken cancellationToken = default)
        => SetAsync(
            (mVer, uVer) => $"{_options.KeyPrefix}m{mVer}:u{uVer}:user:{userId}:dashboard",
            userId,
            dashboard,
            cancellationToken);

    public async Task InvalidateUserAsync(Guid userId, Guid? portfolioId = null, CancellationToken cancellationToken = default)
    {
        if (!_options.Enabled)
        {
            return;
        }

        try
        {
            await _cacheStore.SetStringAsync(
                UserVersionKey(userId),
                Guid.NewGuid().ToString("N"),
                TimeSpan.FromSeconds(Math.Max(60, _options.VersionKeyTtlSeconds)),
                cancellationToken);
        }
        catch (OperationCanceledException) { throw; }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed invalidating portfolio summary cache for user {UserId}.", userId);
        }
    }

    public async Task InvalidateAllOnMarketPriceChangeAsync(CancellationToken cancellationToken = default)
    {
        if (!_options.Enabled)
        {
            return;
        }

        try
        {
            await _cacheStore.SetStringAsync(
                MarketVersionKey(),
                Guid.NewGuid().ToString("N"),
                TimeSpan.FromSeconds(Math.Max(60, _options.VersionKeyTtlSeconds)),
                cancellationToken);
        }
        catch (OperationCanceledException) { throw; }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed invalidating market version in portfolio summary cache.");
        }
    }

    private async Task<T?> GetAsync<T>(
        Func<string, string, string> keyFactory,
        Guid userId,
        CancellationToken cancellationToken)
        where T : class
    {
        if (!_options.Enabled)
        {
            return null;
        }

        try
        {
            var mVer = await GetVersionAsync(MarketVersionKey(), cancellationToken);
            var uVer = await GetVersionAsync(UserVersionKey(userId), cancellationToken);
            var key = keyFactory(mVer, uVer);
            var json = await _cacheStore.GetStringAsync(key, cancellationToken);
            return string.IsNullOrEmpty(json)
                ? null
                : JsonSerializer.Deserialize<T>(json, JsonOptions);
        }
        catch (OperationCanceledException) { throw; }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed reading portfolio summary cache for user {UserId}.", userId);
            return null;
        }
    }

    private async Task SetAsync<T>(
        Func<string, string, string> keyFactory,
        Guid userId,
        T value,
        CancellationToken cancellationToken)
    {
        if (!_options.Enabled)
        {
            return;
        }

        try
        {
            var mVer = await GetVersionAsync(MarketVersionKey(), cancellationToken);
            var uVer = await GetVersionAsync(UserVersionKey(userId), cancellationToken);
            var key = keyFactory(mVer, uVer);
            var json = JsonSerializer.Serialize(value, JsonOptions);
            await _cacheStore.SetStringAsync(
                key,
                json,
                TimeSpan.FromSeconds(Math.Max(1, _options.PortfolioSummaryTtlSeconds)),
                cancellationToken);
        }
        catch (OperationCanceledException) { throw; }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed writing portfolio summary cache for user {UserId}.", userId);
        }
    }

    private async Task<string> GetVersionAsync(string versionKey, CancellationToken cancellationToken)
    {
        var ver = await _cacheStore.GetStringAsync(versionKey, cancellationToken);
        return string.IsNullOrEmpty(ver) ? "0" : ver;
    }

    private string MarketVersionKey() => $"{_options.KeyPrefix}market:ver";
    private string UserVersionKey(Guid userId) => $"{_options.KeyPrefix}user:{userId}:ver";
}
