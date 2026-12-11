using FinancialPlatform.Application.Features.Orders.Commands.CancelOrder;
using FinancialPlatform.Application.Features.Orders.Commands.ExecuteOrder;
using FinancialPlatform.Application.Features.Orders.Commands.PlaceOrder;
using FinancialPlatform.Domain.Entities;
using FinancialPlatform.Domain.Enums;
using FinancialPlatform.Domain.Exceptions;
using FinancialPlatform.UnitTests.TestSupport;

namespace FinancialPlatform.UnitTests.Application.Features.Orders;

public class OrderWorkflowTests
{
    private readonly FakePortfolioRepository _portfolioRepo = new();
    private readonly FakeAssetRepository _assetRepo = new();
    private readonly FakePositionRepository _positionRepo = new();
    private readonly FakeOrderRepository _orderRepo = new();
    private readonly FakeExecutionRepository _executionRepo = new();
    private readonly FakeTransactionRepository _transactionRepo = new();
    private readonly FakeAuditLogRepository _auditRepo = new();
    private readonly FakeUnitOfWork _uow = new();

    private readonly PlaceOrderCommandHandler _placeHandler;
    private readonly ExecuteOrderCommandHandler _executeHandler;
    private readonly CancelOrderCommandHandler _cancelHandler;

    public OrderWorkflowTests()
    {
        _placeHandler = new PlaceOrderCommandHandler(
            _portfolioRepo, _assetRepo, _positionRepo, _orderRepo,
            _executionRepo, _transactionRepo, _auditRepo, _uow);

        _executeHandler = new ExecuteOrderCommandHandler(
            _orderRepo, _portfolioRepo, _assetRepo, _positionRepo,
            _executionRepo, _transactionRepo, _auditRepo, _uow);

        _cancelHandler = new CancelOrderCommandHandler(
            _orderRepo, _portfolioRepo, _assetRepo, _auditRepo);
    }

    [Fact]
    public async Task PlaceOrder_BuyMarketAutoExecute_FillsAndCreatesPositionAndTransaction()
    {
        var userId = Guid.NewGuid();
        var portfolio = Portfolio.Create(userId, "Main");
        var aapl = Asset.Create("AAPL", "Apple Inc.", AssetType.STOCK, 195m);
        await _portfolioRepo.AddAsync(portfolio);
        await _assetRepo.AddAsync(aapl);

        var result = await _placeHandler.Handle(new PlaceOrderCommand(
            userId, portfolio.Id, "AAPL", "BUY", "MARKET", 10m, null, AutoExecute: true));

        Assert.Equal("FILLED", result.Status);
        Assert.NotNull(result.Execution);
        Assert.Equal(1950m, result.Execution!.GrossAmount);

        var pos = await _positionRepo.GetByPortfolioAndAssetAsync(portfolio.Id, aapl.Id);
        Assert.NotNull(pos);
        Assert.Equal(10m, pos!.Quantity);
        Assert.Equal(195m, pos.AverageEntryPrice);
        Assert.Single(_transactionRepo.Items);
    }

    [Fact]
    public async Task PlaceOrder_BuyLimitBelowMarket_StaysPendingUntilPriceDrops()
    {
        var userId = Guid.NewGuid();
        var portfolio = Portfolio.Create(userId, "Main");
        var aapl = Asset.Create("AAPL", "Apple Inc.", AssetType.STOCK, 200m);
        await _portfolioRepo.AddAsync(portfolio);
        await _assetRepo.AddAsync(aapl);

        var placed = await _placeHandler.Handle(new PlaceOrderCommand(
            userId, portfolio.Id, "AAPL", "BUY", "LIMIT", 5m, LimitPrice: 180m, AutoExecute: true));

        Assert.Equal("PENDING", placed.Status);
        Assert.Null(placed.Execution);

        // Price drops to 175 -> execute succeeds
        aapl.RefreshPrice(175m);
        var executed = await _executeHandler.Handle(new ExecuteOrderCommand(userId, placed.Id));
        Assert.Equal("FILLED", executed.Status);

        // Idempotent re-execute returns same execution without creating a second transaction
        var reExecuted = await _executeHandler.Handle(new ExecuteOrderCommand(userId, placed.Id));
        Assert.Equal("FILLED", reExecuted.Status);
        Assert.Single(_transactionRepo.Items);
    }

    [Fact]
    public async Task PlaceOrder_SellExceedingPosition_ThrowsDomainException()
    {
        var userId = Guid.NewGuid();
        var portfolio = Portfolio.Create(userId, "Main");
        var aapl = Asset.Create("AAPL", "Apple Inc.", AssetType.STOCK, 195m);
        await _portfolioRepo.AddAsync(portfolio);
        await _assetRepo.AddAsync(aapl);

        await Assert.ThrowsAsync<DomainException>(() =>
            _placeHandler.Handle(new PlaceOrderCommand(
                userId, portfolio.Id, "AAPL", "SELL", "MARKET", 1m)));
    }

    [Fact]
    public async Task CancelOrder_PendingOrder_CancelsSuccessfully()
    {
        var userId = Guid.NewGuid();
        var portfolio = Portfolio.Create(userId, "Main");
        var aapl = Asset.Create("AAPL", "Apple Inc.", AssetType.STOCK, 200m);
        await _portfolioRepo.AddAsync(portfolio);
        await _assetRepo.AddAsync(aapl);

        var placed = await _placeHandler.Handle(new PlaceOrderCommand(
            userId, portfolio.Id, "AAPL", "BUY", "LIMIT", 5m, LimitPrice: 180m, AutoExecute: false));

        var cancelled = await _cancelHandler.Handle(new CancelOrderCommand(userId, placed.Id));
        Assert.Equal("CANCELLED", cancelled.Status);
    }
}
