namespace CurrencyPortfolio.Domain.Wallets;

public class Wallet
{
    public Guid Id { get; private set; }
    public string Name { get; private set; } = default!;
    public DateTimeOffset CreatedAtUtc { get; private set; }

    private readonly List<WalletBalance> _balances = [];
    public IReadOnlyCollection<WalletBalance> Balances => _balances.AsReadOnly();

    private Wallet() { }

    public static Wallet Create(string name, DateTimeOffset createdAtUtc)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        string trimmed = name.Trim();
        if (trimmed.Length > 100)
        {
            throw new ArgumentException("Wallet name must not exceed 100 characters.", nameof(name));
        }

        return new Wallet
        {
            Id = Guid.NewGuid(),
            Name = trimmed,
            CreatedAtUtc = createdAtUtc
        };
    }

    public WalletBalance GetOrCreateBalance(string currencyCode)
    {
        var existing = _balances.FirstOrDefault(b =>
            b.CurrencyCode.Equals(currencyCode, StringComparison.OrdinalIgnoreCase));

        if (existing is not null)
        {
            return existing;
        }

        var balance = WalletBalance.Create(Id, currencyCode.ToUpperInvariant());
        _balances.Add(balance);
        return balance;
    }

    public WalletBalance? FindBalance(string currencyCode)
    {
        return _balances.FirstOrDefault(b =>
            b.CurrencyCode.Equals(currencyCode, StringComparison.OrdinalIgnoreCase));
    }
}
