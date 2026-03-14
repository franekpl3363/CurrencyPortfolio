namespace CurrencyPortfolio.Application.Transactions;

public sealed class WithdrawResult
{
    public required Guid TransactionId { get; init; }
    public required Guid WalletId { get; init; }
}
