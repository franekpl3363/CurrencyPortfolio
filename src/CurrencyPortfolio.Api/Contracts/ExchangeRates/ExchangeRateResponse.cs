namespace CurrencyPortfolio.Api.Contracts.ExchangeRates;

public sealed class ExchangeRateResponse
{
    public required string CurrencyCode { get; init; }
    public required string CurrencyName { get; init; }
    public required decimal MidRate { get; init; }
}
