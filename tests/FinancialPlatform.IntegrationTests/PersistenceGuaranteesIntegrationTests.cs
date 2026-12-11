using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using FinancialPlatform.Api.Models.Response;
using FinancialPlatform.Application.Abstractions.Persistence;
using FinancialPlatform.Application.Features.Account.DTOs;
using FinancialPlatform.Application.Features.Authentication.DTOs;
using FinancialPlatform.Domain.Exceptions;
using FinancialPlatform.Infrastructure.Persistence;
using FinancialPlatform.IntegrationTests.Fixtures;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace FinancialPlatform.IntegrationTests;

[Collection(PostgresIntegrationCollection.Name)]
public sealed class PersistenceGuaranteesIntegrationTests
{
    private readonly PostgresApiFixture _fixture;

    public PersistenceGuaranteesIntegrationTests(PostgresApiFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task AuditingInterceptor_SetsCreatedByUpdatedAtAndUpdatedBy_FromHttpUser()
    {
        using var client = _fixture.CreateClient();
        var suffix = Guid.NewGuid().ToString("N")[..12];

        var registerRes = await client.PostAsJsonAsync("/api/auth/register", new
        {
            userName = $"audit_{suffix}",
            email = $"audit-{suffix}@example.com",
            password = "Password@123",
        });
        Assert.Equal(HttpStatusCode.OK, registerRes.StatusCode);
        var auth = (await registerRes.Content.ReadFromJsonAsync<ApiResponse<LoginResponse>>())!.Data!;
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth.Token);

        var createRes = await client.PostAsJsonAsync("/api/account/create", new
        {
            name = $"Audit-{suffix}",
            baseCurrency = "USD",
        });
        Assert.Equal(HttpStatusCode.OK, createRes.StatusCode);
        var created = (await createRes.Content.ReadFromJsonAsync<ApiResponse<PortfolioSummaryResponse>>())!.Data!;

        var updateRes = await client.PostAsJsonAsync($"/api/account/{created.Id}/update", new
        {
            name = $"Audit-Updated-{suffix}",
            notes = "Updated via API",
        });
        Assert.Equal(HttpStatusCode.OK, updateRes.StatusCode);

        using var scope = _fixture.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var entity = await dbContext.Portfolios
            .AsNoTracking()
            .SingleAsync(p => p.Id == created.Id);

        Assert.Equal(auth.UserId.ToString(), entity.CreatedBy);
        Assert.NotNull(entity.UpdatedAt);
        Assert.Equal(auth.UserId.ToString(), entity.UpdatedBy);
    }

    [Fact]
    public async Task XminConcurrencyToken_DetectsStaleUpdate_AndUnitOfWorkMapsToConcurrencyConflictException()
    {
        using var client = _fixture.CreateClient();
        var suffix = Guid.NewGuid().ToString("N")[..12];

        var registerRes = await client.PostAsJsonAsync("/api/auth/register", new
        {
            userName = $"conc_{suffix}",
            email = $"conc-{suffix}@example.com",
            password = "Password@123",
        });
        var auth = (await registerRes.Content.ReadFromJsonAsync<ApiResponse<LoginResponse>>())!.Data!;
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth.Token);

        var createRes = await client.PostAsJsonAsync("/api/account/create", new
        {
            name = $"Concurrency-{suffix}",
            baseCurrency = "USD",
        });
        var created = (await createRes.Content.ReadFromJsonAsync<ApiResponse<PortfolioSummaryResponse>>())!.Data!;

        using var scope1 = _fixture.Services.CreateScope();
        using var scope2 = _fixture.Services.CreateScope();

        var db1 = scope1.ServiceProvider.GetRequiredService<AppDbContext>();
        var db2 = scope2.ServiceProvider.GetRequiredService<AppDbContext>();
        var uow2 = scope2.ServiceProvider.GetRequiredService<IUnitOfWork>();

        var p1 = await db1.Portfolios.SingleAsync(p => p.Id == created.Id);
        var p2 = await db2.Portfolios.SingleAsync(p => p.Id == created.Id);

        p1.Rename($"Winner-{suffix}");
        await db1.SaveChangesAsync();

        p2.Rename($"Stale-{suffix}");
        await Assert.ThrowsAsync<ConcurrencyConflictException>(() =>
            uow2.ExecuteInTransactionAsync(async ct =>
            {
                await db2.SaveChangesAsync(ct);
            }));
    }
}
