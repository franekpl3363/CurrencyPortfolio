namespace CurrencyPortfolio.Api.Contracts.ExchangeRates;

public sealed class LatestExchangeRateTableResponse
{
    public required string TableNumber { get; init; }
    public required string EffectiveDate { get; init; }
    public required IReadOnlyList<ExchangeRateResponse> Rates { get; init; }
}
