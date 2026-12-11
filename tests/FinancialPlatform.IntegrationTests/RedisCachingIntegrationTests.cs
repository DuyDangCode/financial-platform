using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using DotNet.Testcontainers.Builders;
using DotNet.Testcontainers.Containers;
using FinancialPlatform.Infrastructure.Caching;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Testcontainers.PostgreSql;

namespace FinancialPlatform.IntegrationTests;

public class RedisCachingIntegrationTests : IAsyncLifetime
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder()
        .WithImage("postgres:16")
        .WithDatabase("financial_platform_redis_test")
        .WithUsername("postgres")
        .WithPassword("postgres")
        .Build();

    private readonly IContainer _redis = new ContainerBuilder()
        .WithImage("redis:7-alpine")
        .WithPortBinding(6379, true)
        .WithWaitStrategy(Wait.ForUnixContainer().UntilPortIsAvailable(6379))
        .Build();

    private string RedisConnectionString => $"{_redis.Hostname}:{_redis.GetMappedPublicPort(6379)}";

    public async Task InitializeAsync()
    {
        await Task.WhenAll(_postgres.StartAsync(), _redis.StartAsync());
    }

    public async Task DisposeAsync()
    {
        await _redis.DisposeAsync();
        await _postgres.DisposeAsync();
    }

    [Fact]
    public async Task RedisCacheStore_DirectProtocolOperations_WorkWithRealRedis()
    {
        var options = Options.Create(new CacheOptions
        {
            Enabled = true,
            RedisConnectTimeoutMs = 1000,
            RedisOperationTimeoutMs = 1000
        });

        using var store = new RedisCacheStore(RedisConnectionString, options, NullLogger<RedisCacheStore>.Instance);

        Assert.True(await store.PingAsync());

        // Test JSON payload containing \r\n and UTF-8 characters
        const string key = "fp:test:protocol";
        const string value = "{\"symbol\":\"AAPL\",\"note\":\"line1\\r\\nline2 — café\"}";

        await store.SetStringAsync(key, value, TimeSpan.FromSeconds(10));
        var fetched = await store.GetStringAsync(key);
        Assert.Equal(value, fetched);

        await store.RemoveAsync(key);
        Assert.Null(await store.GetStringAsync(key));

        // TTL expiration
        await store.SetStringAsync("fp:test:ttl", "expiring", TimeSpan.FromMilliseconds(250));
        Assert.Equal("expiring", await store.GetStringAsync("fp:test:ttl"));
        await Task.Delay(400);
        Assert.Null(await store.GetStringAsync("fp:test:ttl"));
    }

    [Fact]
    public async Task Api_CacheAsideAndInvalidation_WorksEndToEndWithRealRedis()
    {
        await using var factory = CreateFactory(RedisConnectionString);
        using var client = factory.CreateClient();

        // 1. Login as seeded admin to update prices, and register an investor
        var adminToken = await LoginAsync(client, "admin@financialplatform.com", "Admin@123");
        var investorToken = await RegisterAndLoginAsync(client, $"redis-inv-{Guid.NewGuid():N}@test.local");

        // 2. Create a portfolio and buy AAPL
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", investorToken);
        var createPortResp = await client.PostAsJsonAsync("/api/account/create", new
        {
            name = "Redis Portfolio",
            baseCurrency = "USD",
            notes = "Phase 5"
        });
        createPortResp.EnsureSuccessStatusCode();
        var portJson = await createPortResp.Content.ReadFromJsonAsync<JsonElement>(JsonOptions);
        var portfolioId = portJson.GetProperty("data").GetProperty("id").GetGuid();

        var orderResp = await client.PostAsJsonAsync("/api/order/place", new
        {
            portfolioId,
            symbol = "AAPL",
            side = "BUY",
            orderType = "MARKET",
            quantity = 10m,
            autoExecute = true
        });
        orderResp.EnsureSuccessStatusCode();

        // 3. Warm asset, portfolio detail, performance, and dashboard caches
        var assetResp1 = await client.GetAsync("/api/asset/AAPL");
        assetResp1.EnsureSuccessStatusCode();
        var detailResp1 = await client.GetAsync($"/api/account/{portfolioId}");
        detailResp1.EnsureSuccessStatusCode();
        var perfResp1 = await client.GetAsync($"/api/account/{portfolioId}/performance");
        perfResp1.EnsureSuccessStatusCode();
        var dashResp1 = await client.GetAsync("/api/dashboard/overview");
        dashResp1.EnsureSuccessStatusCode();

        // Verify Redis actually holds the asset key
        var cacheStore = factory.Services.GetRequiredService<ICacheStore>();
        var cachedAssetJson = await cacheStore.GetStringAsync("fp:asset:sym:AAPL");
        Assert.False(string.IsNullOrEmpty(cachedAssetJson));

        // 4. Admin refreshes AAPL price -> invalidates asset & portfolio summary caches
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        var refreshResp = await client.PostAsJsonAsync("/api/asset/AAPL/price", new { price = 325.50m });
        refreshResp.EnsureSuccessStatusCode();

        // 5. Investor reads must reflect the new price immediately (325.50 * 10 = 3255.00)
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", investorToken);
        var assetResp2 = await client.GetFromJsonAsync<JsonElement>("/api/asset/AAPL", JsonOptions);
        Assert.Equal(325.50m, assetResp2.GetProperty("data").GetProperty("currentPrice").GetDecimal());

        var detailResp2 = await client.GetFromJsonAsync<JsonElement>($"/api/account/{portfolioId}", JsonOptions);
        Assert.Equal(3255.00m, detailResp2.GetProperty("data").GetProperty("marketValue").GetDecimal());

        var dashResp2 = await client.GetFromJsonAsync<JsonElement>("/api/dashboard/overview", JsonOptions);
        Assert.Equal(3255.00m, dashResp2.GetProperty("data").GetProperty("totalMarketValue").GetDecimal());
    }

    [Fact]
    public async Task Api_DegradesGracefully_WhenRedisIsUnavailable()
    {
        // Unreachable port + fast timeout + circuit breaker
        await using var factory = CreateFactory("127.0.0.1:16399");
        using var client = factory.CreateClient();

        var investorToken = await RegisterAndLoginAsync(client, $"fallback-{Guid.NewGuid():N}@test.local");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", investorToken);

        var assetResp = await client.GetAsync("/api/asset/AAPL");
        Assert.Equal(HttpStatusCode.OK, assetResp.StatusCode);

        var listResp = await client.GetAsync("/api/asset/list");
        Assert.Equal(HttpStatusCode.OK, listResp.StatusCode);

        var createPortResp = await client.PostAsJsonAsync("/api/account/create", new
        {
            name = "Fallback Portfolio",
            baseCurrency = "USD"
        });
        Assert.Equal(HttpStatusCode.OK, createPortResp.StatusCode);

        var dashResp = await client.GetAsync("/api/dashboard/overview");
        Assert.Equal(HttpStatusCode.OK, dashResp.StatusCode);
    }

    [Fact]
    public async Task Api_DegradesGracefully_WhenRedisStopsMidFlight()
    {
        await using var factory = CreateFactory(RedisConnectionString);
        using var client = factory.CreateClient();

        var investorToken = await RegisterAndLoginAsync(client, $"midflight-{Guid.NewGuid():N}@test.local");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", investorToken);

        // Warm cache while Redis is up
        var warmResp = await client.GetAsync("/api/asset/AAPL");
        Assert.Equal(HttpStatusCode.OK, warmResp.StatusCode);

        // Stop Redis container mid-flight
        await _redis.StopAsync();

        // Subsequent reads & writes must still succeed via PostgreSQL
        var afterStopAsset = await client.GetAsync("/api/asset/AAPL");
        Assert.Equal(HttpStatusCode.OK, afterStopAsset.StatusCode);

        var afterStopDash = await client.GetAsync("/api/dashboard/overview");
        Assert.Equal(HttpStatusCode.OK, afterStopDash.StatusCode);
    }

    private WebApplicationFactory<Program> CreateFactory(string redisConnection)
        => new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Development");
            builder.UseSetting("ConnectionStrings:DefaultConnection", _postgres.GetConnectionString());
            builder.UseSetting("ConnectionStrings:Redis", redisConnection);
            builder.UseSetting("Caching:Enabled", "true");
            builder.UseSetting("Caching:RedisConnectTimeoutMs", "150");
            builder.UseSetting("Caching:RedisOperationTimeoutMs", "150");
            builder.UseSetting("Caching:RedisCircuitBreakerSeconds", "30");
            builder.UseSetting("Jwt:Key", "IntegrationTest-FinancialPlatform-JwtSigningKey-32Bytes!");
            builder.UseSetting("Jwt:Issuer", "dev");
            builder.UseSetting("Jwt:Audience", "dev");
            builder.UseSetting("Jwt:ExpiryMinutes", "60");
        });

    private static async Task<string> LoginAsync(HttpClient client, string email, string password)
    {
        var resp = await client.PostAsJsonAsync("/api/auth/login", new { email, password });
        resp.EnsureSuccessStatusCode();
        var json = await resp.Content.ReadFromJsonAsync<JsonElement>(JsonOptions);
        return json.GetProperty("data").GetProperty("token").GetString()!;
    }

    private static async Task<string> RegisterAndLoginAsync(HttpClient client, string email)
    {
        var reg = await client.PostAsJsonAsync("/api/auth/register", new
        {
            email,
            userName = email.Split('@')[0],
            password = "Password@123!",
            firstName = "Test",
            lastName = "Investor"
        });
        reg.EnsureSuccessStatusCode();
        return await LoginAsync(client, email, "Password@123!");
    }
}
