namespace CurrencyPortfolio.Domain.ExchangeRates;

public class ExchangeRate
{
    public Guid Id { get; private set; }
    public Guid ExchangeRateTableId { get; private set; }
    public string CurrencyCode { get; private set; } = default!;
    public string CurrencyName { get; private set; } = default!;
    public decimal MidRate { get; private set; }

    private ExchangeRate() { }

    public static ExchangeRate Create(
        string currencyCode,
        string currencyName,
        decimal midRate)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(currencyCode);
        ArgumentException.ThrowIfNullOrWhiteSpace(currencyName);

        if (midRate <= 0)
        {
            throw new ArgumentException("Mid rate must be positive.", nameof(midRate));
        }

        return new ExchangeRate
        {
            Id = Guid.NewGuid(),
            CurrencyCode = currencyCode.Trim().ToUpperInvariant(),
            CurrencyName = currencyName.Trim(),
            MidRate = midRate
        };
    }

    internal void SetTableId(Guid tableId) => ExchangeRateTableId = tableId;
}
