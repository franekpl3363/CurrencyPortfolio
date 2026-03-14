using CurrencyPortfolio.Domain.ExchangeRates;
using CurrencyPortfolio.Domain.Transactions;
using CurrencyPortfolio.Domain.Wallets;
using Microsoft.EntityFrameworkCore;

namespace CurrencyPortfolio.Application.Abstractions;

public interface ICurrencyPortfolioDbContext
{
    DbSet<Wallet> Wallets { get; }
    DbSet<WalletBalance> WalletBalances { get; }
    DbSet<Transaction> Transactions { get; }
    DbSet<ExchangeRateTable> ExchangeRateTables { get; }
    DbSet<ExchangeRate> ExchangeRates { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
