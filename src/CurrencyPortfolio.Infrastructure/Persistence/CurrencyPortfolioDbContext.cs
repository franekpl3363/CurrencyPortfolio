using CurrencyPortfolio.Application.Abstractions;
using CurrencyPortfolio.Domain.ExchangeRates;
using CurrencyPortfolio.Domain.Transactions;
using CurrencyPortfolio.Domain.Wallets;
using Microsoft.EntityFrameworkCore;

namespace CurrencyPortfolio.Infrastructure.Persistence;

public class CurrencyPortfolioDbContext : DbContext, ICurrencyPortfolioDbContext
{
    public DbSet<Wallet> Wallets => Set<Wallet>();
    public DbSet<WalletBalance> WalletBalances => Set<WalletBalance>();
    public DbSet<Transaction> Transactions => Set<Transaction>();
    public DbSet<ExchangeRateTable> ExchangeRateTables => Set<ExchangeRateTable>();
    public DbSet<ExchangeRate> ExchangeRates => Set<ExchangeRate>();

    public CurrencyPortfolioDbContext(DbContextOptions<CurrencyPortfolioDbContext> options)
        : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(CurrencyPortfolioDbContext).Assembly);
    }
}
