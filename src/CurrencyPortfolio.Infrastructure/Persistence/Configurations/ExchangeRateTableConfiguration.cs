using CurrencyPortfolio.Domain.ExchangeRates;
using CurrencyPortfolio.Infrastructure.Persistence.Converters;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CurrencyPortfolio.Infrastructure.Persistence.Configurations;

public class ExchangeRateTableConfiguration : IEntityTypeConfiguration<ExchangeRateTable>
{
    public void Configure(EntityTypeBuilder<ExchangeRateTable> builder)
    {
        builder.ToTable("ExchangeRateTables");
        builder.HasKey(t => t.Id);

        builder.Property(t => t.TableType)
            .IsRequired()
            .HasMaxLength(5);

        builder.Property(t => t.TableNumber)
            .IsRequired()
            .HasMaxLength(50);

        builder.HasIndex(t => t.TableNumber)
            .IsUnique();

        builder.Property(t => t.EffectiveDate)
            .IsRequired();

        builder.Property(t => t.FetchedAtUtc)
            .IsRequired()
            .HasConversion<DateTimeOffsetToIso8601StringConverter>();

        builder.HasMany(t => t.Rates)
            .WithOne()
            .HasForeignKey(r => r.ExchangeRateTableId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(t => t.Rates)
            .UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
