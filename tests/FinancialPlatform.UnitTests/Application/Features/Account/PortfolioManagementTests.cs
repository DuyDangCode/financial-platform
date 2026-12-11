using FinancialPlatform.Application.Features.Account.Commands.UpdatePortfolio;
using FinancialPlatform.Application.Features.Account.Commands.UpdatePortfolioStatus;
using FinancialPlatform.Application.Features.Account.Queries.GetPortfolioPerformance;
using FinancialPlatform.Domain.Entities;
using FinancialPlatform.Domain.Enums;
using FinancialPlatform.Domain.Exceptions;
using FinancialPlatform.UnitTests.TestSupport;

namespace FinancialPlatform.UnitTests.Application.Features.Account;

public class PortfolioManagementTests
{
    [Fact]
    public async Task UpdatePortfolio_OtherUser_ThrowsDomainException()
    {
        var portfolioRepo = new FakePortfolioRepository();
        var positionRepo = new FakePositionRepository();
        var assetRepo = new FakeAssetRepository();
        var auditRepo = new FakeAuditLogRepository();

        var ownerId = Guid.NewGuid();
        var portfolio = Portfolio.Create(ownerId, "Owner Portfolio");
        await portfolioRepo.AddAsync(portfolio);

        var handler = new UpdatePortfolioCommandHandler(portfolioRepo, positionRepo, assetRepo, auditRepo);

        await Assert.ThrowsAsync<DomainException>(() =>
            handler.Handle(new UpdatePortfolioCommand(Guid.NewGuid(), portfolio.Id, "Hacked", null)));
    }

    [Fact]
    public async Task UpdateStatus_DisableAndActivate_UpdatesStatus()
    {
        var portfolioRepo = new FakePortfolioRepository();
        var positionRepo = new FakePositionRepository();
        var assetRepo = new FakeAssetRepository();
        var auditRepo = new FakeAuditLogRepository();

        var ownerId = Guid.NewGuid();
        var portfolio = Portfolio.Create(ownerId, "Growth");
        await portfolioRepo.AddAsync(portfolio);

        var handler = new UpdatePortfolioStatusCommandHandler(portfolioRepo, positionRepo, assetRepo, auditRepo);

        var disabled = await handler.Handle(new UpdatePortfolioStatusCommand(ownerId, portfolio.Id, "DISABLED"));
        Assert.Equal("DISABLED", disabled.Status);

        var activated = await handler.Handle(new UpdatePortfolioStatusCommand(ownerId, portfolio.Id, "ACTIVE"));
        Assert.Equal("ACTIVE", activated.Status);
    }

    [Fact]
    public async Task GetPerformance_CalculatesValuationAndAllocations()
    {
        var portfolioRepo = new FakePortfolioRepository();
        var positionRepo = new FakePositionRepository();
        var assetRepo = new FakeAssetRepository();

        var ownerId = Guid.NewGuid();
        var portfolio = Portfolio.Create(ownerId, "Tech");
        await portfolioRepo.AddAsync(portfolio);

        var aapl = Asset.Create("AAPL", "Apple Inc.", AssetType.STOCK, 200m);
        await assetRepo.AddAsync(aapl);

        var pos = Position.Create(portfolio.Id, aapl.Id);
        pos.ApplyBuy(10m, 150m);
        await positionRepo.AddAsync(pos);

        var handler = new GetPortfolioPerformanceQueryHandler(portfolioRepo, positionRepo, assetRepo);
        var perf = await handler.Handle(new GetPortfolioPerformanceQuery(ownerId, portfolio.Id));

        Assert.Equal(2000m, perf.TotalMarketValue);
        Assert.Equal(1500m, perf.TotalCostBasis);
        Assert.Equal(500m, perf.UnrealizedPnL);
        Assert.Equal(100m, perf.Allocations.Single().WeightPercent);
    }
}
