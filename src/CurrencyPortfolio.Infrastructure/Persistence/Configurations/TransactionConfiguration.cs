using CurrencyPortfolio.Domain.ExchangeRates;
using CurrencyPortfolio.Domain.Transactions;
using CurrencyPortfolio.Domain.Wallets;
using CurrencyPortfolio.Infrastructure.Persistence.Converters;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CurrencyPortfolio.Infrastructure.Persistence.Configurations;

public class TransactionConfiguration : IEntityTypeConfiguration<Transaction>
{
    public void Configure(EntityTypeBuilder<Transaction> builder)
    {
        builder.ToTable("Transactions");
        builder.HasKey(t => t.Id);

        builder.Property(t => t.Type)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(20);

        builder.Property(t => t.ExecutedAtUtc)
            .IsRequired()
            .HasConversion<DateTimeOffsetToIso8601StringConverter>();

        builder.Property(t => t.SourceCurrencyCode)
            .HasMaxLength(3);

        builder.Property(t => t.SourceAmount)
            .HasPrecision(18, 4);

        builder.Property(t => t.TargetCurrencyCode)
            .HasMaxLength(3);

        builder.Property(t => t.TargetAmount)
            .HasPrecision(18, 4);

        builder.Property(t => t.AppliedSourceRate)
            .HasPrecision(18, 8);

        builder.Property(t => t.AppliedTargetRate)
            .HasPrecision(18, 8);

        builder.HasOne<Wallet>()
            .WithMany()
            .HasForeignKey(t => t.WalletId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne<ExchangeRateTable>()
            .WithMany()
            .HasForeignKey(t => t.ExchangeRateTableId)
            .OnDelete(DeleteBehavior.Restrict)
            .IsRequired(false);

        builder.HasIndex(t => t.WalletId);
        builder.HasIndex(t => t.ExecutedAtUtc);
    }
}
