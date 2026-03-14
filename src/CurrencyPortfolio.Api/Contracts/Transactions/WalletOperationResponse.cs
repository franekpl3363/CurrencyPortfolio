using CurrencyPortfolio.Api.Contracts.Wallets;

namespace CurrencyPortfolio.Api.Contracts.Transactions;

public sealed class WalletOperationResponse
{
    public required Guid WalletId { get; init; }
    public required Guid TransactionId { get; init; }
    public required IReadOnlyList<WalletBalanceResponse> Balances { get; init; }
}
