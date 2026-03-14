using CurrencyPortfolio.Application.Abstractions;
using CurrencyPortfolio.Domain.Transactions;
using CurrencyPortfolio.Domain.ValueObjects;
using CurrencyPortfolio.Domain.Wallets;
using Microsoft.EntityFrameworkCore;

namespace CurrencyPortfolio.Application.Transactions;

public sealed class ConvertFundsHandler
{
    private const decimal PlnImplicitRate = 1.0m;

    private readonly ICurrencyPortfolioDbContext _dbContext;
    private readonly IDateTimeProvider _dateTimeProvider;

    public ConvertFundsHandler(
        ICurrencyPortfolioDbContext dbContext,
        IDateTimeProvider dateTimeProvider)
    {
        _dbContext = dbContext;
        _dateTimeProvider = dateTimeProvider;
    }

    public async Task<ConvertResult> HandleAsync(ConvertFundsCommand command, CancellationToken cancellationToken = default)
    {
        var sourceCurrency = CurrencyCode.Create(command.SourceCurrencyCode);
        var targetCurrency = CurrencyCode.Create(command.TargetCurrencyCode);
        var sourceAmount = MoneyAmount.Create(command.Amount);

        if (sourceCurrency == targetCurrency)
        {
            throw new ArgumentException("Source and target currencies must differ.");
        }

        var latestTable = await _dbContext.ExchangeRateTables
            .Include(t => t.Rates)
            .OrderByDescending(t => t.EffectiveDate)
            .ThenByDescending(t => t.FetchedAtUtc)
            .FirstOrDefaultAsync(cancellationToken)
            ?? throw new KeyNotFoundException("No exchange rate tables available. Sync rates first.");

        decimal sourceRate = GetRate(latestTable, sourceCurrency);
        decimal targetRate = GetRate(latestTable, targetCurrency);

        // Conversion: source_amount × source_mid_rate / target_mid_rate
        decimal rawTargetAmount = sourceAmount.Value * sourceRate / targetRate;
        var targetAmount = MoneyAmount.RoundConversionResult(rawTargetAmount);

        var wallet = await _dbContext.Wallets
            .Include(w => w.Balances)
            .FirstOrDefaultAsync(w => w.Id == command.WalletId, cancellationToken)
            ?? throw new KeyNotFoundException($"Wallet with ID '{command.WalletId}' not found.");

        var sourceBalance = wallet.FindBalance(sourceCurrency.Value)
            ?? throw new InvalidOperationException(
                $"Insufficient funds. No {sourceCurrency.Value} balance exists in wallet '{wallet.Name}'.");

        sourceBalance.Withdraw(sourceAmount.Value);

        var isNewTargetBalance = wallet.FindBalance(targetCurrency.Value) is null;
        var targetBalance = wallet.GetOrCreateBalance(targetCurrency.Value);
        targetBalance.Deposit(targetAmount.Value);

        if (isNewTargetBalance)
        {
            _dbContext.WalletBalances.Add(targetBalance);
        }

        var transaction = Transaction.CreateConversion(
            wallet.Id,
            sourceCurrency.Value,
            sourceAmount.Value,
            targetCurrency.Value,
            targetAmount.Value,
            sourceRate,
            targetRate,
            latestTable.Id,
            _dateTimeProvider.UtcNow);

        _dbContext.Transactions.Add(transaction);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return new ConvertResult
        {
            TransactionId = transaction.Id,
            WalletId = wallet.Id
        };
    }

    private static decimal GetRate(Domain.ExchangeRates.ExchangeRateTable table, CurrencyCode currency)
    {
        if (currency.IsPln)
        {
            return PlnImplicitRate;
        }

        var rate = table.Rates.FirstOrDefault(r =>
            r.CurrencyCode.Equals(currency.Value, StringComparison.OrdinalIgnoreCase));

        if (rate is null)
        {
            throw new KeyNotFoundException(
                $"No exchange rate found for currency '{currency.Value}' in table '{table.TableNumber}'.");
        }

        return rate.MidRate;
    }
}
