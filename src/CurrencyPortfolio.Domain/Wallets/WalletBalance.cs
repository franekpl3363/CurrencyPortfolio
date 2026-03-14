namespace CurrencyPortfolio.Domain.Wallets;

public class WalletBalance
{
    public Guid Id { get; private set; }
    public Guid WalletId { get; private set; }
    public string CurrencyCode { get; private set; } = default!;
    public decimal Amount { get; private set; }
    public long Version { get; private set; }

    private WalletBalance() { }

    internal static WalletBalance Create(Guid walletId, string currencyCode)
    {
        return new WalletBalance
        {
            Id = Guid.NewGuid(),
            WalletId = walletId,
            CurrencyCode = currencyCode.ToUpperInvariant(),
            Amount = 0m,
            Version = 0
        };
    }

    public void Deposit(decimal amount)
    {
        if (amount <= 0)
        {
            throw new ArgumentException("Deposit amount must be positive.", nameof(amount));
        }

        Amount += amount;
        Version++;
    }

    public void Withdraw(decimal amount)
    {
        if (amount <= 0)
        {
            throw new ArgumentException("Withdrawal amount must be positive.", nameof(amount));
        }

        if (amount > Amount)
        {
            throw new InvalidOperationException(
                $"Insufficient funds. Available: {Amount} {CurrencyCode}, requested: {amount} {CurrencyCode}.");
        }

        Amount -= amount;
        Version++;
    }
}
