using System.Diagnostics;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using DotNet.Testcontainers.Builders;
using DotNet.Testcontainers.Containers;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Testcontainers.PostgreSql;
using Xunit.Abstractions;

namespace FinancialPlatform.IntegrationTests;

public class PerformanceBenchmarkIntegrationTests : IAsyncLifetime
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private readonly ITestOutputHelper _output;

    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder()
        .WithImage("postgres:16")
        .WithDatabase("financial_platform_bench")
        .WithUsername("postgres")
        .WithPassword("postgres")
        .Build();

    private readonly IContainer _redis = new ContainerBuilder()
        .WithImage("redis:7-alpine")
        .WithPortBinding(6379, true)
        .WithWaitStrategy(Wait.ForUnixContainer().UntilPortIsAvailable(6379))
        .Build();

    public PerformanceBenchmarkIntegrationTests(ITestOutputHelper output)
    {
        _output = output;
    }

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
    public async Task Benchmark_ReadHeavyPaths_UncachedVsRedisCached()
    {
        var redisConn = $"{_redis.Hostname}:{_redis.GetMappedPublicPort(6379)}";

        await using var uncachedFactory = CreateFactory(cachingEnabled: false, redisConnection: null);
        await using var cachedFactory = CreateFactory(cachingEnabled: true, redisConnection: redisConn);

        using var uncachedClient = uncachedFactory.CreateClient();
        using var cachedClient = cachedFactory.CreateClient();

        // Seed realistic dataset via API on the shared Postgres database
        var email = $"bench-{Guid.NewGuid():N}@test.local";
        var token = await RegisterAndLoginAsync(uncachedClient, email);
        uncachedClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        cachedClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var portfolioIds = new List<Guid>();
        for (var i = 0; i < 3; i++)
        {
            var pResp = await uncachedClient.PostAsJsonAsync("/api/account/create", new
            {
                name = $"Bench Portfolio {i + 1}",
                baseCurrency = "USD"
            });
            pResp.EnsureSuccessStatusCode();
            var pJson = await pResp.Content.ReadFromJsonAsync<JsonElement>(JsonOptions);
            portfolioIds.Add(pJson.GetProperty("data").GetProperty("id").GetGuid());
        }

        var symbols = new[] { "AAPL", "MSFT", "NVDA", "SPY", "QQQ" };
        for (var i = 0; i < 30; i++)
        {
            var resp = await uncachedClient.PostAsJsonAsync("/api/order/place", new
            {
                portfolioId = portfolioIds[i % portfolioIds.Count],
                symbol = symbols[i % symbols.Length],
                side = "BUY",
                orderType = "MARKET",
                quantity = 2m,
                autoExecute = true
            });
            resp.EnsureSuccessStatusCode();
        }

        var primaryPortfolioId = portfolioIds[0];

        var endpoints = new (string Name, string Path)[]
        {
            ("Asset Lookup (By Symbol)", "/api/asset/AAPL"),
            ("Asset List", "/api/asset/list"),
            ("Portfolio List", "/api/account/list"),
            ("Portfolio Detail", $"/api/account/{primaryPortfolioId}"),
            ("Portfolio Performance", $"/api/account/{primaryPortfolioId}/performance"),
            ("Investor Dashboard", "/api/dashboard/overview"),
            ("Order History", $"/api/order/list?portfolioId={primaryPortfolioId}"),
            ("Order History (Filtered)", $"/api/order/list?portfolioId={primaryPortfolioId}&symbol=AAPL"),
            ("Transaction History", $"/api/transaction/list?portfolioId={primaryPortfolioId}")
        };

        const int iterations = 20;
        _output.WriteLine("| Endpoint | Uncached Mean (ms) | Uncached p95 (ms) | Cached Mean (ms) | Cached p95 (ms) |");
        _output.WriteLine("|---|---:|---:|---:|---:|");

        foreach (var (name, path) in endpoints)
        {
            var uncachedSamples = await MeasureAsync(uncachedClient, path, iterations);
            var cachedSamples = await MeasureAsync(cachedClient, path, iterations);

            var uMean = uncachedSamples.Average();
            var uP95 = Percentile(uncachedSamples, 0.95);
            var cMean = cachedSamples.Average();
            var cP95 = Percentile(cachedSamples, 0.95);

            _output.WriteLine($"| {name} | {uMean:F2} | {uP95:F2} | {cMean:F2} | {cP95:F2} |");

            // NFR-002 sanity assertion: all endpoints must stay well under 500ms p95
            Assert.True(uP95 < 500, $"{name} uncached p95 too high: {uP95:F2}ms");
            Assert.True(cP95 < 500, $"{name} cached p95 too high: {cP95:F2}ms");
        }
    }

    private static async Task<double[]> MeasureAsync(HttpClient client, string path, int iterations)
    {
        // Warm-up request (populates JIT + cache when enabled)
        var warmup = await client.GetAsync(path);
        warmup.EnsureSuccessStatusCode();

        var samples = new double[iterations];
        var sw = new Stopwatch();
        for (var i = 0; i < iterations; i++)
        {
            sw.Restart();
            var resp = await client.GetAsync(path);
            sw.Stop();
            resp.EnsureSuccessStatusCode();
            samples[i] = sw.Elapsed.TotalMilliseconds;
        }

        return samples;
    }

    private static double Percentile(double[] values, double percentile)
    {
        var sorted = values.OrderBy(v => v).ToArray();
        var index = (int)Math.Ceiling(percentile * sorted.Length) - 1;
        return sorted[Math.Clamp(index, 0, sorted.Length - 1)];
    }

    private WebApplicationFactory<Program> CreateFactory(bool cachingEnabled, string? redisConnection)
        => new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Development");
            builder.UseSetting("ConnectionStrings:DefaultConnection", _postgres.GetConnectionString());
            if (!string.IsNullOrEmpty(redisConnection))
            {
                builder.UseSetting("ConnectionStrings:Redis", redisConnection);
            }
            builder.UseSetting("Caching:Enabled", cachingEnabled ? "true" : "false");
            builder.UseSetting("Jwt:Key", "IntegrationTest-FinancialPlatform-JwtSigningKey-32Bytes!");
            builder.UseSetting("Jwt:Issuer", "dev");
            builder.UseSetting("Jwt:Audience", "dev");
            builder.UseSetting("Jwt:ExpiryMinutes", "60");
        });

    private static async Task<string> RegisterAndLoginAsync(HttpClient client, string email)
    {
        var reg = await client.PostAsJsonAsync("/api/auth/register", new
        {
            email,
            userName = email.Split('@')[0],
            password = "Password@123!",
            firstName = "Bench",
            lastName = "Investor"
        });
        reg.EnsureSuccessStatusCode();

        var login = await client.PostAsJsonAsync("/api/auth/login", new
        {
            email,
            password = "Password@123!"
        });
        login.EnsureSuccessStatusCode();
        var json = await login.Content.ReadFromJsonAsync<JsonElement>(JsonOptions);
        return json.GetProperty("data").GetProperty("token").GetString()!;
    }
}
