using CurrencyPortfolio.Application.Abstractions;
using CurrencyPortfolio.Domain.Transactions;
using CurrencyPortfolio.Domain.Wallets;
using Microsoft.EntityFrameworkCore;

namespace CurrencyPortfolio.Application.Transactions;

public sealed class GetWalletTransactionHistoryHandler
{
    private readonly ICurrencyPortfolioDbContext _dbContext;

    public GetWalletTransactionHistoryHandler(ICurrencyPortfolioDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<List<Transaction>> HandleAsync(
        GetWalletTransactionHistoryQuery query,
        CancellationToken cancellationToken = default)
    {
        bool walletExists = await _dbContext.Wallets
            .AnyAsync(w => w.Id == query.WalletId, cancellationToken);

        if (!walletExists)
        {
            throw new KeyNotFoundException($"Wallet with ID '{query.WalletId}' not found.");
        }

        return await _dbContext.Transactions
            .Where(t => t.WalletId == query.WalletId)
            .OrderByDescending(t => t.ExecutedAtUtc)
            .ToListAsync(cancellationToken);
    }
}
