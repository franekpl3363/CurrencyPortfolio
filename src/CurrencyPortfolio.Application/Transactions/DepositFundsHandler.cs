using CurrencyPortfolio.Application.Abstractions;
using CurrencyPortfolio.Domain.Transactions;
using CurrencyPortfolio.Domain.ValueObjects;
using CurrencyPortfolio.Domain.Wallets;
using Microsoft.EntityFrameworkCore;

namespace CurrencyPortfolio.Application.Transactions;

public sealed class DepositFundsHandler
{
    private readonly ICurrencyPortfolioDbContext _dbContext;
    private readonly IDateTimeProvider _dateTimeProvider;

    public DepositFundsHandler(
        ICurrencyPortfolioDbContext dbContext,
        IDateTimeProvider dateTimeProvider)
    {
        _dbContext = dbContext;
        _dateTimeProvider = dateTimeProvider;
    }

    public async Task<DepositResult> HandleAsync(DepositFundsCommand command, CancellationToken cancellationToken = default)
    {
        var currencyCode = CurrencyCode.Create(command.CurrencyCode);
        var amount = MoneyAmount.Create(command.Amount);

        if (!currencyCode.IsPln)
        {
            var latestTable = await _dbContext.ExchangeRateTables
                .Include(t => t.Rates)
                .OrderByDescending(t => t.EffectiveDate)
                .ThenByDescending(t => t.FetchedAtUtc)
                .FirstOrDefaultAsync(cancellationToken);

            bool currencyExists = latestTable?.Rates
                .Any(r => r.CurrencyCode == currencyCode.Value) ?? false;

            if (!currencyExists)
            {
                throw new ArgumentException($"Currency '{currencyCode.Value}' is not supported. Only PLN and currencies from the latest synced NBP Table B are allowed.");
            }
        }

        var wallet = await _dbContext.Wallets
            .Include(w => w.Balances)
            .FirstOrDefaultAsync(w => w.Id == command.WalletId, cancellationToken)
            ?? throw new KeyNotFoundException($"Wallet with ID '{command.WalletId}' not found.");

        var isNewBalance = wallet.FindBalance(currencyCode.Value) is null;
        var balance = wallet.GetOrCreateBalance(currencyCode.Value);
        balance.Deposit(amount.Value);

        if (isNewBalance)
        {
            _dbContext.WalletBalances.Add(balance);
        }

        var transaction = Transaction.CreateDeposit(
            wallet.Id,
            currencyCode.Value,
            amount.Value,
            _dateTimeProvider.UtcNow);

        _dbContext.Transactions.Add(transaction);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return new DepositResult
        {
            TransactionId = transaction.Id,
            WalletId = wallet.Id
        };
    }
}
