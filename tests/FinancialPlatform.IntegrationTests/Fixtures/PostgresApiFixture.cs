using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Testcontainers.PostgreSql;

namespace FinancialPlatform.IntegrationTests.Fixtures;

public sealed class PostgresApiFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder()
        .WithImage("postgres:16")
        .WithDatabase("financial_platform_test")
        .WithUsername("postgres")
        .WithPassword("postgres")
        .Build();

    private WebApplicationFactory<Program>? _factory;

    public IServiceProvider Services =>
        _factory?.Services ?? throw new InvalidOperationException("Factory is not initialized.");

    public HttpClient CreateClient() =>
        _factory?.CreateClient() ?? throw new InvalidOperationException("Factory is not initialized.");

    public async Task InitializeAsync()
    {
        await _postgres.StartAsync();

        _factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Development");
            builder.UseSetting("ConnectionStrings:DefaultConnection", _postgres.GetConnectionString());
            builder.UseSetting("Jwt:Key", "IntegrationTest-FinancialPlatform-JwtSigningKey-32Bytes!");
            builder.UseSetting("Jwt:Issuer", "dev");
            builder.UseSetting("Jwt:Audience", "dev");
            builder.UseSetting("Jwt:ExpiryMinutes", "60");
        });

        // Trigger host startup (runs MigrateAsync + SeedData.SeedAsync).
        using var client = _factory.CreateClient();
    }

    public async Task DisposeAsync()
    {
        if (_factory is not null)
        {
            await _factory.DisposeAsync();
        }

        await _postgres.DisposeAsync();
    }
}

[CollectionDefinition(Name)]
public sealed class PostgresIntegrationCollection : ICollectionFixture<PostgresApiFixture>
{
    public const string Name = "PostgresIntegration";
}
