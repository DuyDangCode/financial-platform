using FinancialPlatform.Application.Features.Account.DTOs;
using FinancialPlatform.Application.Features.Assets.DTOs;
using FinancialPlatform.Application.Features.Dashboard.DTOs;

namespace FinancialPlatform.Application.Abstractions.Caching;

public sealed class NullMarketDataCache : IMarketDataCache
{
    public static readonly NullMarketDataCache Instance = new();

    private NullMarketDataCache() { }

    public Task<AssetResponse?> GetAssetBySymbolAsync(string symbol, CancellationToken cancellationToken = default)
        => Task.FromResult<AssetResponse?>(null);

    public Task SetAssetAsync(AssetResponse asset, CancellationToken cancellationToken = default)
        => Task.CompletedTask;

    public Task<IReadOnlyList<AssetResponse>?> GetAssetListAsync(string? search, string? assetType, string? status, CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<AssetResponse>?>(null);

    public Task SetAssetListAsync(string? search, string? assetType, string? status, IReadOnlyList<AssetResponse> assets, CancellationToken cancellationToken = default)
        => Task.CompletedTask;

    public Task InvalidateAssetAsync(Guid assetId, string symbol, CancellationToken cancellationToken = default)
        => Task.CompletedTask;
}

public sealed class NullPortfolioSummaryCache : IPortfolioSummaryCache
{
    public static readonly NullPortfolioSummaryCache Instance = new();

    private NullPortfolioSummaryCache() { }

    public Task<IReadOnlyList<PortfolioSummaryResponse>?> GetPortfoliosAsync(Guid userId, CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<PortfolioSummaryResponse>?>(null);

    public Task SetPortfoliosAsync(Guid userId, IReadOnlyList<PortfolioSummaryResponse> summaries, CancellationToken cancellationToken = default)
        => Task.CompletedTask;

    public Task<PortfolioDetailResponse?> GetPortfolioDetailAsync(Guid userId, Guid portfolioId, CancellationToken cancellationToken = default)
        => Task.FromResult<PortfolioDetailResponse?>(null);

    public Task SetPortfolioDetailAsync(Guid userId, Guid portfolioId, PortfolioDetailResponse detail, CancellationToken cancellationToken = default)
        => Task.CompletedTask;

    public Task<PortfolioPerformanceResponse?> GetPortfolioPerformanceAsync(Guid userId, Guid portfolioId, CancellationToken cancellationToken = default)
        => Task.FromResult<PortfolioPerformanceResponse?>(null);

    public Task SetPortfolioPerformanceAsync(Guid userId, Guid portfolioId, PortfolioPerformanceResponse performance, CancellationToken cancellationToken = default)
        => Task.CompletedTask;

    public Task<InvestorDashboardResponse?> GetDashboardAsync(Guid userId, CancellationToken cancellationToken = default)
        => Task.FromResult<InvestorDashboardResponse?>(null);

    public Task SetDashboardAsync(Guid userId, InvestorDashboardResponse dashboard, CancellationToken cancellationToken = default)
        => Task.CompletedTask;

    public Task InvalidateUserAsync(Guid userId, Guid? portfolioId = null, CancellationToken cancellationToken = default)
        => Task.CompletedTask;

    public Task InvalidateAllOnMarketPriceChangeAsync(CancellationToken cancellationToken = default)
        => Task.CompletedTask;
}

internal static class SafeCache
{
    public static async Task<T?> GetAsync<T>(Func<Task<T?>> action)
        where T : class
    {
        try
        {
            return await action();
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch
        {
            return null;
        }
    }

    public static async Task RunAsync(Func<Task> action)
    {
        try
        {
            await action();
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch
        {
            // Fail-open: cache errors must never break application reads or writes.
        }
    }
}
