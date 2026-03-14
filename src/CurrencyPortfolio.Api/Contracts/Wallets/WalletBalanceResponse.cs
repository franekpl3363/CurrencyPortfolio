namespace CurrencyPortfolio.Api.Contracts.Wallets;

public sealed class WalletBalanceResponse
{
    public required string CurrencyCode { get; init; }
    public required decimal Amount { get; init; }
}
