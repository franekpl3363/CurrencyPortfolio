namespace CurrencyPortfolio.Application.Transactions;

public sealed class ConvertResult
{
    public required Guid TransactionId { get; init; }
    public required Guid WalletId { get; init; }
}
