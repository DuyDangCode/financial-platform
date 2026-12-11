using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using FinancialPlatform.Api.Models.Response;
using FinancialPlatform.Application.Features.Account.DTOs;
using FinancialPlatform.Application.Features.Assets.DTOs;
using FinancialPlatform.Application.Features.Authentication.DTOs;
using FinancialPlatform.Application.Features.Dashboard.DTOs;
using FinancialPlatform.Application.Features.Orders.DTOs;
using FinancialPlatform.Application.Features.Transactions.DTOs;
using FinancialPlatform.IntegrationTests.Fixtures;

namespace FinancialPlatform.IntegrationTests;

[Collection(PostgresIntegrationCollection.Name)]
public sealed class TradingEndToEndIntegrationTests
{
    private readonly PostgresApiFixture _fixture;

    public TradingEndToEndIntegrationTests(PostgresApiFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task TradingWorkflow_PortfolioBuyPendingCancelSellAndDashboard_PersistsEndToEnd()
    {
        using var client = _fixture.CreateClient();
        var suffix = Guid.NewGuid().ToString("N")[..12];

        // 1. Register user
        var registerRes = await client.PostAsJsonAsync("/api/auth/register", new
        {
            userName = $"trader_{suffix}",
            email = $"trader-{suffix}@example.com",
            password = "Password@123",
        });
        Assert.Equal(HttpStatusCode.OK, registerRes.StatusCode);
        var auth = (await registerRes.Content.ReadFromJsonAsync<ApiResponse<LoginResponse>>())!.Data!;
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth.Token);

        // 2. Create portfolio
        var createPortfolioRes = await client.PostAsJsonAsync("/api/account/create", new
        {
            name = $"Core-{suffix}",
            baseCurrency = "USD",
            notes = "Integration test portfolio",
        });
        Assert.Equal(HttpStatusCode.OK, createPortfolioRes.StatusCode);
        var portfolio = (await createPortfolioRes.Content.ReadFromJsonAsync<ApiResponse<PortfolioSummaryResponse>>())!.Data!;

        // 3. List seeded assets
        var assetsRes = await client.GetAsync("/api/asset/list?search=AAPL");
        Assert.Equal(HttpStatusCode.OK, assetsRes.StatusCode);
        var assets = (await assetsRes.Content.ReadFromJsonAsync<ApiResponse<List<AssetResponse>>>())!.Data!;
        var aapl = Assert.Single(assets, a => a.Symbol == "AAPL");

        // 4. Place MARKET BUY (autoExecute: true)
        var buyRes = await client.PostAsJsonAsync("/api/order/place", new
        {
            portfolioId = portfolio.Id,
            symbol = aapl.Symbol,
            side = "BUY",
            orderType = "MARKET",
            quantity = 4m,
            autoExecute = true,
        });
        Assert.Equal(HttpStatusCode.OK, buyRes.StatusCode);
        var buyOrder = (await buyRes.Content.ReadFromJsonAsync<ApiResponse<OrderDetailResponse>>())!.Data!;
        Assert.Equal("FILLED", buyOrder.Status);
        Assert.NotNull(buyOrder.Execution);

        // 5. Place LIMIT BUY below market (autoExecute: false) -> PENDING, then Cancel
        var limitBuyRes = await client.PostAsJsonAsync("/api/order/place", new
        {
            portfolioId = portfolio.Id,
            symbol = aapl.Symbol,
            side = "BUY",
            orderType = "LIMIT",
            quantity = 2m,
            limitPrice = 50.00m,
            autoExecute = false,
        });
        Assert.Equal(HttpStatusCode.OK, limitBuyRes.StatusCode);
        var pendingOrder = (await limitBuyRes.Content.ReadFromJsonAsync<ApiResponse<OrderDetailResponse>>())!.Data!;
        Assert.Equal("PENDING", pendingOrder.Status);

        var cancelRes = await client.PostAsJsonAsync($"/api/order/{pendingOrder.Id}/cancel", new { });
        Assert.Equal(HttpStatusCode.OK, cancelRes.StatusCode);
        var cancelledOrder = (await cancelRes.Content.ReadFromJsonAsync<ApiResponse<OrderDetailResponse>>())!.Data!;
        Assert.Equal("CANCELLED", cancelledOrder.Status);

        // 6. Place MARKET SELL for 1 share
        var sellRes = await client.PostAsJsonAsync("/api/order/place", new
        {
            portfolioId = portfolio.Id,
            symbol = aapl.Symbol,
            side = "SELL",
            orderType = "MARKET",
            quantity = 1m,
            autoExecute = true,
        });
        Assert.Equal(HttpStatusCode.OK, sellRes.StatusCode);
        var sellOrder = (await sellRes.Content.ReadFromJsonAsync<ApiResponse<OrderDetailResponse>>())!.Data!;
        Assert.Equal("FILLED", sellOrder.Status);

        // 7. Verify transactions & dashboard overview
        var txRes = await client.GetAsync($"/api/transaction/list?portfolioId={portfolio.Id}");
        Assert.Equal(HttpStatusCode.OK, txRes.StatusCode);
        var txs = (await txRes.Content.ReadFromJsonAsync<ApiResponse<List<TransactionResponse>>>())!.Data!;
        Assert.Equal(2, txs.Count);

        var dashRes = await client.GetAsync("/api/dashboard/overview");
        Assert.Equal(HttpStatusCode.OK, dashRes.StatusCode);
        var dash = (await dashRes.Content.ReadFromJsonAsync<ApiResponse<InvestorDashboardResponse>>())!.Data!;
        Assert.Equal(1, dash.TotalPortfolios);
        Assert.Equal(0, dash.PendingOrdersCount);
        Assert.True(dash.TotalMarketValue > 0);
    }
}
