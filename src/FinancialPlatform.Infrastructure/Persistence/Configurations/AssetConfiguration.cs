using FinancialPlatform.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FinancialPlatform.Infrastructure.Persistence.Configurations;

public class AssetConfiguration : IEntityTypeConfiguration<Asset>
{
    public void Configure(EntityTypeBuilder<Asset> builder)
    {
        builder.HasKey(a => a.Id);

        builder.Property(a => a.Symbol)
            .IsRequired()
            .HasMaxLength(16);

        builder.Property(a => a.Name)
            .IsRequired()
            .HasMaxLength(256);

        builder.Property(a => a.AssetType)
            .HasConversion<string>()
            .HasMaxLength(32);

        builder.Property(a => a.Status)
            .HasConversion<string>()
            .HasMaxLength(32);

        builder.Property(a => a.CurrentPrice)
            .HasPrecision(18, 4);

        builder.Property(a => a.Currency)
            .IsRequired()
            .HasMaxLength(3);

        builder.HasIndex(a => a.Symbol)
            .IsUnique();
    }
}
