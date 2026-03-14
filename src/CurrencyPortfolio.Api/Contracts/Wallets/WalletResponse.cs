namespace CurrencyPortfolio.Api.Contracts.Wallets;

public sealed class WalletResponse
{
    public required Guid Id { get; init; }
    public required string Name { get; init; }
    public required IReadOnlyList<WalletBalanceResponse> Balances { get; init; }
}
