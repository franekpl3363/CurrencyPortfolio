namespace CurrencyPortfolio.Domain.Transactions;

public class Transaction
{
    public Guid Id { get; private set; }
    public Guid WalletId { get; private set; }
    public TransactionType Type { get; private set; }
    public DateTimeOffset ExecutedAtUtc { get; private set; }
    public string? SourceCurrencyCode { get; private set; }
    public decimal? SourceAmount { get; private set; }
    public string? TargetCurrencyCode { get; private set; }
    public decimal? TargetAmount { get; private set; }
    public decimal? AppliedSourceRate { get; private set; }
    public decimal? AppliedTargetRate { get; private set; }
    public Guid? ExchangeRateTableId { get; private set; }

    private Transaction() { }

    public static Transaction CreateDeposit(
        Guid walletId,
        string currencyCode,
        decimal amount,
        DateTimeOffset executedAtUtc)
    {
        return new Transaction
        {
            Id = Guid.NewGuid(),
            WalletId = walletId,
            Type = TransactionType.Deposit,
            ExecutedAtUtc = executedAtUtc,
            SourceCurrencyCode = currencyCode.ToUpperInvariant(),
            SourceAmount = amount
        };
    }

    public static Transaction CreateWithdrawal(
        Guid walletId,
        string currencyCode,
        decimal amount,
        DateTimeOffset executedAtUtc)
    {
        return new Transaction
        {
            Id = Guid.NewGuid(),
            WalletId = walletId,
            Type = TransactionType.Withdrawal,
            ExecutedAtUtc = executedAtUtc,
            SourceCurrencyCode = currencyCode.ToUpperInvariant(),
            SourceAmount = amount
        };
    }

    public static Transaction CreateConversion(
        Guid walletId,
        string sourceCurrencyCode,
        decimal sourceAmount,
        string targetCurrencyCode,
        decimal targetAmount,
        decimal appliedSourceRate,
        decimal appliedTargetRate,
        Guid exchangeRateTableId,
        DateTimeOffset executedAtUtc)
    {
        return new Transaction
        {
            Id = Guid.NewGuid(),
            WalletId = walletId,
            Type = TransactionType.Conversion,
            ExecutedAtUtc = executedAtUtc,
            SourceCurrencyCode = sourceCurrencyCode.ToUpperInvariant(),
            SourceAmount = sourceAmount,
            TargetCurrencyCode = targetCurrencyCode.ToUpperInvariant(),
            TargetAmount = targetAmount,
            AppliedSourceRate = appliedSourceRate,
            AppliedTargetRate = appliedTargetRate,
            ExchangeRateTableId = exchangeRateTableId
        };
    }
}
