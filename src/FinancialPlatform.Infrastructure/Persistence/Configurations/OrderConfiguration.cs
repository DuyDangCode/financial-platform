using FinancialPlatform.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FinancialPlatform.Infrastructure.Persistence.Configurations;

public class OrderConfiguration : IEntityTypeConfiguration<Order>
{
    public void Configure(EntityTypeBuilder<Order> builder)
    {
        builder.HasKey(o => o.Id);

        builder.Property(o => o.Side)
            .HasConversion<string>()
            .HasMaxLength(32);

        builder.Property(o => o.OrderType)
            .HasConversion<string>()
            .HasMaxLength(32);

        builder.Property(o => o.Status)
            .HasConversion<string>()
            .HasMaxLength(32);

        builder.Property(o => o.Quantity)
            .HasPrecision(18, 8);

        builder.Property(o => o.FilledQuantity)
            .HasPrecision(18, 8);

        builder.Property(o => o.LimitPrice)
            .HasPrecision(18, 4);

        builder.Property(o => o.RejectionReason)
            .HasMaxLength(256);

        builder.HasIndex(o => new { o.PortfolioId, o.CreatedAt });
        builder.HasIndex(o => new { o.PortfolioId, o.Status });
    }
}
