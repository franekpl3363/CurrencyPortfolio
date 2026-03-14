using CurrencyPortfolio.Application.Abstractions;
using CurrencyPortfolio.Domain.Transactions;
using CurrencyPortfolio.Domain.ValueObjects;
using CurrencyPortfolio.Domain.Wallets;
using Microsoft.EntityFrameworkCore;

namespace CurrencyPortfolio.Application.Transactions;

public sealed class WithdrawFundsHandler
{
    private readonly ICurrencyPortfolioDbContext _dbContext;
    private readonly IDateTimeProvider _dateTimeProvider;

    public WithdrawFundsHandler(
        ICurrencyPortfolioDbContext dbContext,
        IDateTimeProvider dateTimeProvider)
    {
        _dbContext = dbContext;
        _dateTimeProvider = dateTimeProvider;
    }

    public async Task<WithdrawResult> HandleAsync(WithdrawFundsCommand command, CancellationToken cancellationToken = default)
    {
        var currencyCode = CurrencyCode.Create(command.CurrencyCode);
        var amount = MoneyAmount.Create(command.Amount);

        var wallet = await _dbContext.Wallets
            .Include(w => w.Balances)
            .FirstOrDefaultAsync(w => w.Id == command.WalletId, cancellationToken)
            ?? throw new KeyNotFoundException($"Wallet with ID '{command.WalletId}' not found.");

        var balance = wallet.FindBalance(currencyCode.Value)
            ?? throw new InvalidOperationException(
                $"Insufficient funds. No {currencyCode.Value} balance exists in wallet '{wallet.Name}'.");

        balance.Withdraw(amount.Value);

        var transaction = Transaction.CreateWithdrawal(
            wallet.Id,
            currencyCode.Value,
            amount.Value,
            _dateTimeProvider.UtcNow);

        _dbContext.Transactions.Add(transaction);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return new WithdrawResult
        {
            TransactionId = transaction.Id,
            WalletId = wallet.Id
        };
    }
}
