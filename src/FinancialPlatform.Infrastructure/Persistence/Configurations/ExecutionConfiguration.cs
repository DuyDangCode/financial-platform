using FinancialPlatform.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FinancialPlatform.Infrastructure.Persistence.Configurations;

public class ExecutionConfiguration : IEntityTypeConfiguration<Execution>
{
    public void Configure(EntityTypeBuilder<Execution> builder)
    {
        builder.HasKey(e => e.Id);

        builder.Property(e => e.ExecutedQuantity)
            .HasPrecision(18, 8);

        builder.Property(e => e.ExecutionPrice)
            .HasPrecision(18, 4);

        builder.Property(e => e.Fee)
            .HasPrecision(18, 4);

        builder.HasIndex(e => e.OrderId)
            .IsUnique()
            .HasDatabaseName("IX_Executions_OrderId");
    }
}
