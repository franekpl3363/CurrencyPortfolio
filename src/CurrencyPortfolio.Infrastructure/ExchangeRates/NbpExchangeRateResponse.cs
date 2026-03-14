using System.Text.Json.Serialization;

namespace CurrencyPortfolio.Infrastructure.ExchangeRates;

public class NbpExchangeRateResponse
{
    [JsonPropertyName("table")]
    public string Table { get; set; } = default!;

    [JsonPropertyName("no")]
    public string No { get; set; } = default!;

    [JsonPropertyName("effectiveDate")]
    public string EffectiveDate { get; set; } = default!;

    [JsonPropertyName("rates")]
    public List<NbpRateEntry> Rates { get; set; } = [];
}

public class NbpRateEntry
{
    [JsonPropertyName("currency")]
    public string Currency { get; set; } = default!;

    [JsonPropertyName("code")]
    public string Code { get; set; } = default!;

    [JsonPropertyName("mid")]
    public decimal Mid { get; set; }
}
