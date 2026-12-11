using FinancialPlatform.Domain.Constants;
using FinancialPlatform.Domain.Entities;
using FinancialPlatform.Domain.Enums;
using FinancialPlatform.Application.Abstractions.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace FinancialPlatform.Infrastructure.Persistence;

public static class SeedData
{
    public static async Task SeedAsync(IServiceProvider services, bool seedDemoUsers = false)
    {
        using var scope = services.CreateScope();

        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var passwordHasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher>();
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>()
            .CreateLogger(nameof(SeedData));

        if (dbContext.Database.IsRelational())
        {
            await dbContext.Database.MigrateAsync();
        }
        else
        {
            await dbContext.Database.EnsureCreatedAsync();
        }

        if (!await dbContext.Roles.AnyAsync())
        {
            dbContext.Roles.AddRange(
                Role.Create(RoleNames.Investor),
                Role.Create(RoleNames.Administrator));
            await dbContext.SaveChangesAsync();
            logger.LogInformation("Seeded default roles: {Investor}, {Administrator}", RoleNames.Investor, RoleNames.Administrator);
        }

        var investorRole = await dbContext.Roles.FirstAsync(r => r.Name == RoleNames.Investor);
        var adminRole = await dbContext.Roles.FirstAsync(r => r.Name == RoleNames.Administrator);

        if (seedDemoUsers)
        {
            var demoUser = await dbContext.Users.FirstOrDefaultAsync(u => u.Email == "demo@financialplatform.com");
            if (demoUser is null)
            {
                demoUser = User.Create(
                    "demo",
                    "demo@financialplatform.com",
                    passwordHasher.Hash("Demo@123"),
                    firstName: "Demo",
                    lastName: "User",
                    displayName: "Demo User");

                dbContext.Users.Add(demoUser);
                await dbContext.SaveChangesAsync();

                logger.LogInformation("Seeded development demo user: {Email}", demoUser.Email);
            }

            if (!await dbContext.UserRoles.AnyAsync(ur => ur.UserId == demoUser.Id && ur.RoleId == investorRole.Id))
            {
                dbContext.UserRoles.Add(UserRole.Create(demoUser.Id, investorRole.Id));
                await dbContext.SaveChangesAsync();
            }

            var adminUser = await dbContext.Users.FirstOrDefaultAsync(u => u.Email == "admin@financialplatform.com");
            if (adminUser is null)
            {
                adminUser = User.Create(
                    "admin",
                    "admin@financialplatform.com",
                    passwordHasher.Hash("Admin@123"),
                    firstName: "Platform",
                    lastName: "Administrator",
                    displayName: "Platform Administrator");

                dbContext.Users.Add(adminUser);
                await dbContext.SaveChangesAsync();

                logger.LogInformation("Seeded development admin user: {Email}", adminUser.Email);
            }

            if (!await dbContext.UserRoles.AnyAsync(ur => ur.UserId == adminUser.Id && ur.RoleId == adminRole.Id))
            {
                dbContext.UserRoles.Add(UserRole.Create(adminUser.Id, adminRole.Id));
                await dbContext.SaveChangesAsync();
            }

            if (!await dbContext.UserRoles.AnyAsync(ur => ur.UserId == adminUser.Id && ur.RoleId == investorRole.Id))
            {
                dbContext.UserRoles.Add(UserRole.Create(adminUser.Id, investorRole.Id));
                await dbContext.SaveChangesAsync();
            }
        }

        if (!await dbContext.Assets.AnyAsync())
        {
            var assets = new[]
            {
                Asset.Create("AAPL", "Apple Inc.", AssetType.STOCK, 195.00m),
                Asset.Create("MSFT", "Microsoft Corporation", AssetType.STOCK, 420.00m),
                Asset.Create("NVDA", "NVIDIA Corporation", AssetType.STOCK, 128.50m),
                Asset.Create("GOOGL", "Alphabet Inc.", AssetType.STOCK, 178.25m),
                Asset.Create("AMZN", "Amazon.com, Inc.", AssetType.STOCK, 192.40m),
                Asset.Create("SPY", "SPDR S&P 500 ETF Trust", AssetType.ETF, 512.00m),
                Asset.Create("QQQ", "Invesco QQQ Trust", AssetType.ETF, 445.50m),
                Asset.Create("VTI", "Vanguard Total Stock Market ETF", AssetType.ETF, 268.00m),
            };

            dbContext.Assets.AddRange(assets);
            await dbContext.SaveChangesAsync();

            logger.LogInformation("Seeded {Count} initial assets.", assets.Length);
        }
    }
}
