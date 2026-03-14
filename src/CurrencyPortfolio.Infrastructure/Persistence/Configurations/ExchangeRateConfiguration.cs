using CurrencyPortfolio.Domain.ExchangeRates;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CurrencyPortfolio.Infrastructure.Persistence.Configurations;

public class ExchangeRateConfiguration : IEntityTypeConfiguration<ExchangeRate>
{
    public void Configure(EntityTypeBuilder<ExchangeRate> builder)
    {
        builder.ToTable("ExchangeRates");
        builder.HasKey(r => r.Id);

        builder.Property(r => r.CurrencyCode)
            .IsRequired()
            .HasMaxLength(3);

        builder.Property(r => r.CurrencyName)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(r => r.MidRate)
            .HasPrecision(18, 8)
            .IsRequired();

        builder.HasIndex(r => new { r.ExchangeRateTableId, r.CurrencyCode })
            .IsUnique();
    }
}
