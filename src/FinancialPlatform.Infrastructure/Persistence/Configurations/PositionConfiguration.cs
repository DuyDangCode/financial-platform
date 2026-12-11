using FinancialPlatform.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FinancialPlatform.Infrastructure.Persistence.Configurations;

public class PositionConfiguration : IEntityTypeConfiguration<Position>
{
    public void Configure(EntityTypeBuilder<Position> builder)
    {
        builder.HasKey(p => p.Id);

        builder.Property(p => p.Quantity)
            .HasPrecision(18, 8);

        builder.Property(p => p.AverageEntryPrice)
            .HasPrecision(18, 4);

        builder.Property(p => p.RealizedPnL)
            .HasPrecision(18, 4);

        builder.HasIndex(p => new { p.PortfolioId, p.AssetId })
            .IsUnique();
    }
}
