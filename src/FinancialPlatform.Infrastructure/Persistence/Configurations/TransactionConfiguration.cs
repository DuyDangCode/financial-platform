using FinancialPlatform.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FinancialPlatform.Infrastructure.Persistence.Configurations;

public class TransactionConfiguration : IEntityTypeConfiguration<Transaction>
{
    public void Configure(EntityTypeBuilder<Transaction> builder)
    {
        builder.HasKey(t => t.Id);

        builder.Property(t => t.Side)
            .HasConversion<string>()
            .HasMaxLength(16);

        builder.Property(t => t.Quantity)
            .HasPrecision(18, 8);

        builder.Property(t => t.Price)
            .HasPrecision(18, 4);

        builder.Property(t => t.GrossAmount)
            .HasPrecision(18, 4);

        builder.Property(t => t.Fee)
            .HasPrecision(18, 4);

        builder.HasIndex(t => t.ExecutionId)
            .IsUnique()
            .HasDatabaseName("IX_Transactions_ExecutionId");

        builder.HasIndex(t => new { t.PortfolioId, t.ExecutedAt });
    }
}
