using FinancialPlatform.Application.Abstractions.Caching;
using FinancialPlatform.Application.Abstractions.Identity;
using FinancialPlatform.Application.Abstractions.Persistence;
using FinancialPlatform.Domain.Interfaces;
using FinancialPlatform.Infrastructure.Caching;
using FinancialPlatform.Infrastructure.Identity;
using FinancialPlatform.Infrastructure.Persistence;
using FinancialPlatform.Infrastructure.Persistence.Interceptors;
using FinancialPlatform.Infrastructure.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace FinancialPlatform.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration
    )
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection");

        services.AddScoped(sp => new AuditingSaveChangesInterceptor(sp.GetService<ICurrentUserService>()));

        services.AddDbContext<AppDbContext>((sp, options) =>
        {
            if (!string.IsNullOrWhiteSpace(connectionString))
            {
                options.UseNpgsql(connectionString);
            }
            else
            {
                options.UseInMemoryDatabase("FinancialPlatformDemoDb");
            }

            options.AddInterceptors(sp.GetRequiredService<AuditingSaveChangesInterceptor>());
        });

        services.Configure<JwtSettings>(configuration.GetSection(JwtSettings.SectionName));

        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IRoleRepository, RoleRepository>();
        services.AddScoped<IRefreshTokenRepository, RefreshTokenRepository>();
        services.AddScoped<IPasswordResetTokenRepository, PasswordResetTokenRepository>();
        services.AddScoped<IPortfolioRepository, PortfolioRepository>();
        services.AddScoped<IAssetRepository, AssetRepository>();
        services.AddScoped<IPositionRepository, PositionRepository>();
        services.AddScoped<IOrderRepository, OrderRepository>();
        services.AddScoped<IExecutionRepository, ExecutionRepository>();
        services.AddScoped<ITransactionRepository, TransactionRepository>();
        services.AddScoped<IAuditLogRepository, AuditLogRepository>();
        services.AddScoped<IUnitOfWork, EfUnitOfWork>();
        services.AddSingleton<IPasswordHasher, PasswordHasher>();
        services.AddSingleton<IJwtTokenGenerator, JwtTokenGenerator>();
        services.AddSingleton<IRefreshTokenGenerator, RefreshTokenGenerator>();
        services.AddScoped<IAuthSessionIssuer, AuthSessionIssuer>();

        services.Configure<CacheOptions>(configuration.GetSection(CacheOptions.SectionName));
        services.AddMemoryCache();

        var cacheOptions = configuration.GetSection(CacheOptions.SectionName).Get<CacheOptions>() ?? new CacheOptions();
        var redisConnection = configuration.GetConnectionString("Redis");

        services.AddSingleton<ICacheStore>(sp =>
        {
            if (!cacheOptions.Enabled)
            {
                return NullCacheStore.Instance;
            }

            if (!string.IsNullOrWhiteSpace(redisConnection))
            {
                return new RedisCacheStore(
                    redisConnection,
                    sp.GetRequiredService<IOptions<CacheOptions>>(),
                    sp.GetRequiredService<ILogger<RedisCacheStore>>());
            }

            return new MemoryCacheStore(sp.GetRequiredService<Microsoft.Extensions.Caching.Memory.IMemoryCache>());
        });

        services.AddSingleton<IMarketDataCache, MarketDataCache>();
        services.AddSingleton<IPortfolioSummaryCache, PortfolioSummaryCache>();

        return services;
    }
}
