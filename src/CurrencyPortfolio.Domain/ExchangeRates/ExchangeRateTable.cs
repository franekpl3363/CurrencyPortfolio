namespace CurrencyPortfolio.Domain.ExchangeRates;

public class ExchangeRateTable
{
    public Guid Id { get; private set; }
    public string TableType { get; private set; } = default!;
    public string TableNumber { get; private set; } = default!;
    public DateOnly EffectiveDate { get; private set; }
    public DateTimeOffset FetchedAtUtc { get; private set; }

    private readonly List<ExchangeRate> _rates = [];
    public IReadOnlyCollection<ExchangeRate> Rates => _rates.AsReadOnly();

    private ExchangeRateTable() { }

    public static ExchangeRateTable Create(
        string tableType,
        string tableNumber,
        DateOnly effectiveDate,
        DateTimeOffset fetchedAtUtc,
        IEnumerable<ExchangeRate> rates)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(tableType);
        ArgumentException.ThrowIfNullOrWhiteSpace(tableNumber);
        ArgumentNullException.ThrowIfNull(rates);

        var ratesList = rates.ToList();
        if (ratesList.Count == 0)
        {
            throw new ArgumentException("Exchange rate table must contain at least one rate.", nameof(rates));
        }

        var table = new ExchangeRateTable
        {
            Id = Guid.NewGuid(),
            TableType = tableType,
            TableNumber = tableNumber,
            EffectiveDate = effectiveDate,
            FetchedAtUtc = fetchedAtUtc
        };

        foreach (var rate in ratesList)
        {
            rate.SetTableId(table.Id);
            table._rates.Add(rate);
        }

        return table;
    }
}
