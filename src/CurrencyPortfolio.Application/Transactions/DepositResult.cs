namespace CurrencyPortfolio.Application.Transactions;

public sealed class DepositResult
{
    public required Guid TransactionId { get; init; }
    public required Guid WalletId { get; init; }
}
