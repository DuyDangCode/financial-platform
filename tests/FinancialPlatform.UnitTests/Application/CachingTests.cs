using FinancialPlatform.Application.Abstractions.Caching;
using FinancialPlatform.Application.Features.Account.Commands.CreatePortfolio;
using FinancialPlatform.Application.Features.Account.Commands.UpdatePortfolio;
using FinancialPlatform.Application.Features.Account.Commands.UpdatePortfolioStatus;
using FinancialPlatform.Application.Features.Account.DTOs;
using FinancialPlatform.Application.Features.Account.Queries.GetPortfolioDetail;
using FinancialPlatform.Application.Features.Account.Queries.GetPortfolioPerformance;
using FinancialPlatform.Application.Features.Account.Queries.ListPortfolios;
using FinancialPlatform.Application.Features.Assets.Commands.CreateAsset;
using FinancialPlatform.Application.Features.Assets.Commands.RefreshAssetPrice;
using FinancialPlatform.Application.Features.Assets.Commands.UpdateAssetStatus;
using FinancialPlatform.Application.Features.Assets.DTOs;
using FinancialPlatform.Application.Features.Assets.Queries.GetAssetBySymbol;
using FinancialPlatform.Application.Features.Assets.Queries.ListAssets;
using FinancialPlatform.Application.Features.Dashboard.DTOs;
using FinancialPlatform.Application.Features.Dashboard.Queries.GetInvestorDashboard;
using FinancialPlatform.Application.Features.Orders.Commands.CancelOrder;
using FinancialPlatform.Application.Features.Orders.Commands.ExecuteOrder;
using FinancialPlatform.Application.Features.Orders.Commands.PlaceOrder;
using FinancialPlatform.Domain.Entities;
using FinancialPlatform.Domain.Enums;
using FinancialPlatform.UnitTests.TestSupport;

namespace FinancialPlatform.UnitTests.Application;

public class CachingTests
{
    [Fact]
    public async Task GetAssetBySymbol_ReturnsCachedValue_WithoutHittingRepository()
    {
        var assetRepo = new FakeAssetRepository();
        var cache = new SpyMarketDataCache();
        var handler = new GetAssetBySymbolQueryHandler(assetRepo, cache);

        var aapl = Asset.Create("AAPL", "Apple Inc.", AssetType.STOCK, 190m);
        await assetRepo.AddAsync(aapl);

        var first = await handler.Handle(new GetAssetBySymbolQuery("AAPL"));
        Assert.Equal(190m, first.CurrentPrice);
        Assert.Equal(1, cache.SetAssetCalls);

        // Mutate repo directly without invalidating cache to prove second call hits cache.
        aapl.RefreshPrice(250m);
        var second = await handler.Handle(new GetAssetBySymbolQuery("AAPL"));
        Assert.Equal(190m, second.CurrentPrice);
        Assert.Equal(2, cache.GetAssetCalls);
    }

    [Fact]
    public async Task ListAssets_CachesAndInvalidatesOnRefreshPrice()
    {
        var assetRepo = new FakeAssetRepository();
        var marketCache = new SpyMarketDataCache();
        var portfolioCache = new SpyPortfolioSummaryCache();

        var aapl = Asset.Create("AAPL", "Apple Inc.", AssetType.STOCK, 190m);
        await assetRepo.AddAsync(aapl);

        var listHandler = new ListAssetsQueryHandler(assetRepo, marketCache);
        var refreshHandler = new RefreshAssetPriceCommandHandler(assetRepo, marketCache, portfolioCache);

        var first = await listHandler.Handle(new ListAssetsQuery());
        Assert.Single(first);
        Assert.Equal(190m, first[0].CurrentPrice);

        await refreshHandler.Handle(new RefreshAssetPriceCommand("AAPL", 215m));

        Assert.Equal(1, marketCache.InvalidateCalls);
        Assert.Equal(1, portfolioCache.MarketInvalidationCalls);

        var afterRefresh = await listHandler.Handle(new ListAssetsQuery());
        Assert.Equal(215m, afterRefresh[0].CurrentPrice);
    }

    [Fact]
    public async Task CreateAndUpdateAssetStatus_InvalidateCaches()
    {
        var assetRepo = new FakeAssetRepository();
        var marketCache = new SpyMarketDataCache();
        var portfolioCache = new SpyPortfolioSummaryCache();

        var createHandler = new CreateAssetCommandHandler(assetRepo, marketCache);
        var statusHandler = new UpdateAssetStatusCommandHandler(assetRepo, marketCache, portfolioCache);

        await createHandler.Handle(new CreateAssetCommand("MSFT", "Microsoft", "STOCK", 400m, "USD"));
        Assert.Equal(1, marketCache.InvalidateCalls);

        await statusHandler.Handle(new UpdateAssetStatusCommand("MSFT", "INACTIVE"));
        Assert.Equal(2, marketCache.InvalidateCalls);
        Assert.Equal(1, portfolioCache.MarketInvalidationCalls);
    }

    [Fact]
    public async Task PortfolioAndDashboardQueries_UseCacheAside_AndInvalidateOnMutations()
    {
        var userId = Guid.NewGuid();
        var portfolioRepo = new FakePortfolioRepository();
        var positionRepo = new FakePositionRepository();
        var assetRepo = new FakeAssetRepository();
        var orderRepo = new FakeOrderRepository();
        var executionRepo = new FakeExecutionRepository();
        var txRepo = new FakeTransactionRepository();
        var auditRepo = new FakeAuditLogRepository();
        var unitOfWork = new FakeUnitOfWork();
        var cache = new SpyPortfolioSummaryCache();

        var aapl = Asset.Create("AAPL", "Apple Inc.", AssetType.STOCK, 100m);
        await assetRepo.AddAsync(aapl);

        var createPortfolio = new CreatePortfolioCommandHandler(portfolioRepo, auditRepo, cache);
        var created = await createPortfolio.Handle(new CreatePortfolioCommand(userId, "Core", "USD", null));
        Assert.Equal(1, cache.UserInvalidationCalls);

        var listPortfolios = new ListPortfoliosQueryHandler(portfolioRepo, positionRepo, assetRepo, cache);
        var detailHandler = new GetPortfolioDetailQueryHandler(portfolioRepo, positionRepo, assetRepo, cache);
        var perfHandler = new GetPortfolioPerformanceQueryHandler(portfolioRepo, positionRepo, assetRepo, cache);
        var dashHandler = new GetInvestorDashboardQueryHandler(portfolioRepo, positionRepo, orderRepo, txRepo, assetRepo, cache);

        // Warm all 4 caches
        await listPortfolios.Handle(new ListPortfoliosQuery(userId));
        await detailHandler.Handle(new GetPortfolioDetailQuery(userId, created.Id));
        await perfHandler.Handle(new GetPortfolioPerformanceQuery(userId, created.Id));
        await dashHandler.Handle(new GetInvestorDashboardQuery(userId));

        // Second calls hit cache
        await listPortfolios.Handle(new ListPortfoliosQuery(userId));
        await detailHandler.Handle(new GetPortfolioDetailQuery(userId, created.Id));
        await perfHandler.Handle(new GetPortfolioPerformanceQuery(userId, created.Id));
        await dashHandler.Handle(new GetInvestorDashboardQuery(userId));

        Assert.Equal(2, cache.PortfoliosHits + cache.PortfoliosMisses);
        Assert.Equal(1, cache.PortfoliosHits);
        Assert.Equal(1, cache.DetailHits);
        Assert.Equal(1, cache.PerfHits);
        Assert.Equal(1, cache.DashboardHits);

        // PlaceOrder invalidates user cache
        var placeOrder = new PlaceOrderCommandHandler(
            portfolioRepo, assetRepo, positionRepo, orderRepo, executionRepo, txRepo, auditRepo, unitOfWork, cache);
        await placeOrder.Handle(new PlaceOrderCommand(userId, created.Id, "AAPL", "BUY", "MARKET", 2m, null, true));
        Assert.Equal(2, cache.UserInvalidationCalls);

        // Dashboard now recomputes from DB and shows updated market value 200
        var updatedDash = await dashHandler.Handle(new GetInvestorDashboardQuery(userId));
        Assert.Equal(200m, updatedDash.TotalMarketValue);
    }

    [Fact]
    public async Task PortfolioUpdateStatusAndOrderCancelExecute_InvalidateUserCache()
    {
        var userId = Guid.NewGuid();
        var portfolioRepo = new FakePortfolioRepository();
        var positionRepo = new FakePositionRepository();
        var assetRepo = new FakeAssetRepository();
        var orderRepo = new FakeOrderRepository();
        var executionRepo = new FakeExecutionRepository();
        var txRepo = new FakeTransactionRepository();
        var auditRepo = new FakeAuditLogRepository();
        var unitOfWork = new FakeUnitOfWork();
        var cache = new SpyPortfolioSummaryCache();

        var portfolio = Portfolio.Create(userId, "Growth", "USD", null);
        await portfolioRepo.AddAsync(portfolio);
        var aapl = Asset.Create("AAPL", "Apple Inc.", AssetType.STOCK, 100m);
        await assetRepo.AddAsync(aapl);

        var updateHandler = new UpdatePortfolioCommandHandler(portfolioRepo, positionRepo, assetRepo, auditRepo, cache);
        await updateHandler.Handle(new UpdatePortfolioCommand(userId, portfolio.Id, "Growth 2", "Updated"));
        Assert.Equal(1, cache.UserInvalidationCalls);

        var statusHandler = new UpdatePortfolioStatusCommandHandler(portfolioRepo, positionRepo, assetRepo, auditRepo, cache);
        await statusHandler.Handle(new UpdatePortfolioStatusCommand(userId, portfolio.Id, "DISABLED"));
        await statusHandler.Handle(new UpdatePortfolioStatusCommand(userId, portfolio.Id, "ACTIVE"));
        Assert.Equal(3, cache.UserInvalidationCalls);

        var placeHandler = new PlaceOrderCommandHandler(
            portfolioRepo, assetRepo, positionRepo, orderRepo, executionRepo, txRepo, auditRepo, unitOfWork, cache);
        var pendingOrder = await placeHandler.Handle(
            new PlaceOrderCommand(userId, portfolio.Id, "AAPL", "BUY", "LIMIT", 1m, 95m, false));
        Assert.Equal(4, cache.UserInvalidationCalls);

        var cancelHandler = new CancelOrderCommandHandler(orderRepo, portfolioRepo, assetRepo, auditRepo, cache);
        await cancelHandler.Handle(new CancelOrderCommand(userId, pendingOrder.Id));
        Assert.Equal(5, cache.UserInvalidationCalls);

        var pendingForExec = await placeHandler.Handle(
            new PlaceOrderCommand(userId, portfolio.Id, "AAPL", "BUY", "MARKET", 1m, null, false));
        var execHandler = new ExecuteOrderCommandHandler(
            orderRepo, portfolioRepo, assetRepo, positionRepo, executionRepo, txRepo, auditRepo, unitOfWork, cache);
        await execHandler.Handle(new ExecuteOrderCommand(userId, pendingForExec.Id));
        Assert.Equal(7, cache.UserInvalidationCalls);
    }

    [Fact]
    public async Task HandlersDegradeGracefully_WhenCacheThrows()
    {
        var userId = Guid.NewGuid();
        var assetRepo = new FakeAssetRepository();
        var portfolioRepo = new FakePortfolioRepository();
        var positionRepo = new FakePositionRepository();
        var orderRepo = new FakeOrderRepository();
        var txRepo = new FakeTransactionRepository();
        var auditRepo = new FakeAuditLogRepository();

        var aapl = Asset.Create("AAPL", "Apple Inc.", AssetType.STOCK, 150m);
        await assetRepo.AddAsync(aapl);
        var portfolio = Portfolio.Create(userId, "Resilient", "USD", null);
        await portfolioRepo.AddAsync(portfolio);

        var throwingMarket = new ThrowingMarketDataCache();
        var throwingPortfolio = new ThrowingPortfolioSummaryCache();

        var getAsset = new GetAssetBySymbolQueryHandler(assetRepo, throwingMarket);
        var listAssets = new ListAssetsQueryHandler(assetRepo, throwingMarket);
        var refreshPrice = new RefreshAssetPriceCommandHandler(assetRepo, throwingMarket, throwingPortfolio);
        var listPortfolios = new ListPortfoliosQueryHandler(portfolioRepo, positionRepo, assetRepo, throwingPortfolio);
        var getDetail = new GetPortfolioDetailQueryHandler(portfolioRepo, positionRepo, assetRepo, throwingPortfolio);
        var getPerf = new GetPortfolioPerformanceQueryHandler(portfolioRepo, positionRepo, assetRepo, throwingPortfolio);
        var getDash = new GetInvestorDashboardQueryHandler(portfolioRepo, positionRepo, orderRepo, txRepo, assetRepo, throwingPortfolio);

        Assert.Equal(150m, (await getAsset.Handle(new GetAssetBySymbolQuery("AAPL"))).CurrentPrice);
        Assert.Single(await listAssets.Handle(new ListAssetsQuery()));
        Assert.Equal(160m, (await refreshPrice.Handle(new RefreshAssetPriceCommand("AAPL", 160m))).CurrentPrice);
        Assert.Single(await listPortfolios.Handle(new ListPortfoliosQuery(userId)));
        Assert.Equal("Resilient", (await getDetail.Handle(new GetPortfolioDetailQuery(userId, portfolio.Id))).Name);
        Assert.Equal(portfolio.Id, (await getPerf.Handle(new GetPortfolioPerformanceQuery(userId, portfolio.Id))).PortfolioId);
        Assert.Equal(0m, (await getDash.Handle(new GetInvestorDashboardQuery(userId))).TotalMarketValue);
    }

    private sealed class SpyMarketDataCache : IMarketDataCache
    {
        private readonly Dictionary<string, AssetResponse> _bySymbol = new(StringComparer.OrdinalIgnoreCase);
        private IReadOnlyList<AssetResponse>? _list;

        public int GetAssetCalls { get; private set; }
        public int SetAssetCalls { get; private set; }
        public int InvalidateCalls { get; private set; }

        public Task<AssetResponse?> GetAssetBySymbolAsync(string symbol, CancellationToken cancellationToken = default)
        {
            GetAssetCalls++;
            return Task.FromResult(_bySymbol.TryGetValue(symbol, out var asset) ? asset : null);
        }

        public Task SetAssetAsync(AssetResponse asset, CancellationToken cancellationToken = default)
        {
            SetAssetCalls++;
            _bySymbol[asset.Symbol] = asset;
            return Task.CompletedTask;
        }

        public Task<IReadOnlyList<AssetResponse>?> GetAssetListAsync(string? search, string? assetType, string? status, CancellationToken cancellationToken = default)
            => Task.FromResult(_list);

        public Task SetAssetListAsync(string? search, string? assetType, string? status, IReadOnlyList<AssetResponse> assets, CancellationToken cancellationToken = default)
        {
            _list = assets;
            return Task.CompletedTask;
        }

        public Task InvalidateAssetAsync(Guid assetId, string symbol, CancellationToken cancellationToken = default)
        {
            InvalidateCalls++;
            _bySymbol.Remove(symbol);
            _list = null;
            return Task.CompletedTask;
        }
    }

    private sealed class SpyPortfolioSummaryCache : IPortfolioSummaryCache
    {
        private readonly Dictionary<Guid, IReadOnlyList<PortfolioSummaryResponse>> _portfolios = new();
        private readonly Dictionary<(Guid, Guid), PortfolioDetailResponse> _details = new();
        private readonly Dictionary<(Guid, Guid), PortfolioPerformanceResponse> _perfs = new();
        private readonly Dictionary<Guid, InvestorDashboardResponse> _dashboards = new();

        public int PortfoliosHits { get; private set; }
        public int PortfoliosMisses { get; private set; }
        public int DetailHits { get; private set; }
        public int PerfHits { get; private set; }
        public int DashboardHits { get; private set; }
        public int UserInvalidationCalls { get; private set; }
        public int MarketInvalidationCalls { get; private set; }

        public Task<IReadOnlyList<PortfolioSummaryResponse>?> GetPortfoliosAsync(Guid userId, CancellationToken cancellationToken = default)
        {
            if (_portfolios.TryGetValue(userId, out var val)) { PortfoliosHits++; return Task.FromResult<IReadOnlyList<PortfolioSummaryResponse>?>(val); }
            PortfoliosMisses++;
            return Task.FromResult<IReadOnlyList<PortfolioSummaryResponse>?>(null);
        }

        public Task SetPortfoliosAsync(Guid userId, IReadOnlyList<PortfolioSummaryResponse> summaries, CancellationToken cancellationToken = default)
        {
            _portfolios[userId] = summaries;
            return Task.CompletedTask;
        }

        public Task<PortfolioDetailResponse?> GetPortfolioDetailAsync(Guid userId, Guid portfolioId, CancellationToken cancellationToken = default)
        {
            if (_details.TryGetValue((userId, portfolioId), out var val)) { DetailHits++; return Task.FromResult<PortfolioDetailResponse?>(val); }
            return Task.FromResult<PortfolioDetailResponse?>(null);
        }

        public Task SetPortfolioDetailAsync(Guid userId, Guid portfolioId, PortfolioDetailResponse detail, CancellationToken cancellationToken = default)
        {
            _details[(userId, portfolioId)] = detail;
            return Task.CompletedTask;
        }

        public Task<PortfolioPerformanceResponse?> GetPortfolioPerformanceAsync(Guid userId, Guid portfolioId, CancellationToken cancellationToken = default)
        {
            if (_perfs.TryGetValue((userId, portfolioId), out var val)) { PerfHits++; return Task.FromResult<PortfolioPerformanceResponse?>(val); }
            return Task.FromResult<PortfolioPerformanceResponse?>(null);
        }

        public Task SetPortfolioPerformanceAsync(Guid userId, Guid portfolioId, PortfolioPerformanceResponse performance, CancellationToken cancellationToken = default)
        {
            _perfs[(userId, portfolioId)] = performance;
            return Task.CompletedTask;
        }

        public Task<InvestorDashboardResponse?> GetDashboardAsync(Guid userId, CancellationToken cancellationToken = default)
        {
            if (_dashboards.TryGetValue(userId, out var val)) { DashboardHits++; return Task.FromResult<InvestorDashboardResponse?>(val); }
            return Task.FromResult<InvestorDashboardResponse?>(null);
        }

        public Task SetDashboardAsync(Guid userId, InvestorDashboardResponse dashboard, CancellationToken cancellationToken = default)
        {
            _dashboards[userId] = dashboard;
            return Task.CompletedTask;
        }

        public Task InvalidateUserAsync(Guid userId, Guid? portfolioId = null, CancellationToken cancellationToken = default)
        {
            UserInvalidationCalls++;
            _portfolios.Remove(userId);
            _dashboards.Remove(userId);
            foreach (var key in _details.Keys.Where(k => k.Item1 == userId).ToList()) _details.Remove(key);
            foreach (var key in _perfs.Keys.Where(k => k.Item1 == userId).ToList()) _perfs.Remove(key);
            return Task.CompletedTask;
        }

        public Task InvalidateAllOnMarketPriceChangeAsync(CancellationToken cancellationToken = default)
        {
            MarketInvalidationCalls++;
            _portfolios.Clear();
            _details.Clear();
            _perfs.Clear();
            _dashboards.Clear();
            return Task.CompletedTask;
        }
    }

    private sealed class ThrowingMarketDataCache : IMarketDataCache
    {
        public Task<AssetResponse?> GetAssetBySymbolAsync(string symbol, CancellationToken cancellationToken = default) => throw new InvalidOperationException("Redis down");
        public Task SetAssetAsync(AssetResponse asset, CancellationToken cancellationToken = default) => throw new InvalidOperationException("Redis down");
        public Task<IReadOnlyList<AssetResponse>?> GetAssetListAsync(string? search, string? assetType, string? status, CancellationToken cancellationToken = default) => throw new InvalidOperationException("Redis down");
        public Task SetAssetListAsync(string? search, string? assetType, string? status, IReadOnlyList<AssetResponse> assets, CancellationToken cancellationToken = default) => throw new InvalidOperationException("Redis down");
        public Task InvalidateAssetAsync(Guid assetId, string symbol, CancellationToken cancellationToken = default) => throw new InvalidOperationException("Redis down");
    }

    private sealed class ThrowingPortfolioSummaryCache : IPortfolioSummaryCache
    {
        public Task<IReadOnlyList<PortfolioSummaryResponse>?> GetPortfoliosAsync(Guid userId, CancellationToken cancellationToken = default) => throw new InvalidOperationException("Redis down");
        public Task SetPortfoliosAsync(Guid userId, IReadOnlyList<PortfolioSummaryResponse> summaries, CancellationToken cancellationToken = default) => throw new InvalidOperationException("Redis down");
        public Task<PortfolioDetailResponse?> GetPortfolioDetailAsync(Guid userId, Guid portfolioId, CancellationToken cancellationToken = default) => throw new InvalidOperationException("Redis down");
        public Task SetPortfolioDetailAsync(Guid userId, Guid portfolioId, PortfolioDetailResponse detail, CancellationToken cancellationToken = default) => throw new InvalidOperationException("Redis down");
        public Task<PortfolioPerformanceResponse?> GetPortfolioPerformanceAsync(Guid userId, Guid portfolioId, CancellationToken cancellationToken = default) => throw new InvalidOperationException("Redis down");
        public Task SetPortfolioPerformanceAsync(Guid userId, Guid portfolioId, PortfolioPerformanceResponse performance, CancellationToken cancellationToken = default) => throw new InvalidOperationException("Redis down");
        public Task<InvestorDashboardResponse?> GetDashboardAsync(Guid userId, CancellationToken cancellationToken = default) => throw new InvalidOperationException("Redis down");
        public Task SetDashboardAsync(Guid userId, InvestorDashboardResponse dashboard, CancellationToken cancellationToken = default) => throw new InvalidOperationException("Redis down");
        public Task InvalidateUserAsync(Guid userId, Guid? portfolioId = null, CancellationToken cancellationToken = default) => throw new InvalidOperationException("Redis down");
        public Task InvalidateAllOnMarketPriceChangeAsync(CancellationToken cancellationToken = default) => throw new InvalidOperationException("Redis down");
    }
}
