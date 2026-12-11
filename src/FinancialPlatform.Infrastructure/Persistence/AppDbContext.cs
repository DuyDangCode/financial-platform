using FinancialPlatform.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace FinancialPlatform.Infrastructure.Persistence;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options)
        : base(options) { }

    public DbSet<User> Users => Set<User>();
    public DbSet<Role> Roles => Set<Role>();
    public DbSet<UserRole> UserRoles => Set<UserRole>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<PasswordResetToken> PasswordResetTokens => Set<PasswordResetToken>();
    public DbSet<Portfolio> Portfolios => Set<Portfolio>();
    public DbSet<Asset> Assets => Set<Asset>();
    public DbSet<Position> Positions => Set<Position>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<Execution> Executions => Set<Execution>();
    public DbSet<Transaction> Transactions => Set<Transaction>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);

        if (Database.IsNpgsql())
        {
            modelBuilder.Entity<User>().Property<uint>("xmin").IsRowVersion();
            modelBuilder.Entity<Role>().Property<uint>("xmin").IsRowVersion();
            modelBuilder.Entity<Portfolio>().Property<uint>("xmin").IsRowVersion();
            modelBuilder.Entity<Position>().Property<uint>("xmin").IsRowVersion();
            modelBuilder.Entity<Order>().Property<uint>("xmin").IsRowVersion();
            modelBuilder.Entity<Asset>().Property<uint>("xmin").IsRowVersion();
        }

        base.OnModelCreating(modelBuilder);
    }
}

