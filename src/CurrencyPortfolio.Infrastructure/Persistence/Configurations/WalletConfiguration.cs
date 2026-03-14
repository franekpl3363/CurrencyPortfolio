using CurrencyPortfolio.Domain.Wallets;
using CurrencyPortfolio.Infrastructure.Persistence.Converters;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CurrencyPortfolio.Infrastructure.Persistence.Configurations;

public class WalletConfiguration : IEntityTypeConfiguration<Wallet>
{
    public void Configure(EntityTypeBuilder<Wallet> builder)
    {
        builder.ToTable("Wallets");
        builder.HasKey(w => w.Id);

        builder.Property(w => w.Name)
            .IsRequired()
            .HasMaxLength(100);

        builder.HasIndex(w => w.Name)
            .IsUnique();

        builder.Property(w => w.CreatedAtUtc)
            .IsRequired()
            .HasConversion<DateTimeOffsetToIso8601StringConverter>();

        builder.HasMany(w => w.Balances)
            .WithOne()
            .HasForeignKey(b => b.WalletId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(w => w.Balances)
            .UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
