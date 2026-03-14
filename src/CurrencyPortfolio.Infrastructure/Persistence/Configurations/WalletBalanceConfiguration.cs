using CurrencyPortfolio.Domain.Wallets;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CurrencyPortfolio.Infrastructure.Persistence.Configurations;

public class WalletBalanceConfiguration : IEntityTypeConfiguration<WalletBalance>
{
    public void Configure(EntityTypeBuilder<WalletBalance> builder)
    {
        builder.ToTable("WalletBalances");
        builder.HasKey(b => b.Id);

        builder.Property(b => b.CurrencyCode)
            .IsRequired()
            .HasMaxLength(3);

        builder.Property(b => b.Amount)
            .HasPrecision(18, 4)
            .IsRequired();

        builder.Property(b => b.Version)
            .IsConcurrencyToken();

        builder.HasIndex(b => new { b.WalletId, b.CurrencyCode })
            .IsUnique();
    }
}
