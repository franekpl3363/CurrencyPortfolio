namespace CurrencyPortfolio.Domain.Wallets;

public sealed class DuplicateWalletNameException : InvalidOperationException
{
    public string WalletName { get; }

    public DuplicateWalletNameException(string walletName)
        : base($"A wallet with name '{walletName}' already exists.")
    {
        WalletName = walletName;
    }
}
