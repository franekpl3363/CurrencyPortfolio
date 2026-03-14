namespace CurrencyPortfolio.Infrastructure.Configuration;

public class ExchangeRateSyncOptions
{
    public const string SectionName = "ExchangeRateSync";

    public string NbpApiBaseUrl { get; set; } = "https://api.nbp.pl";
    public string TimeZoneId { get; set; } = "Europe/Warsaw";
    public string ScheduledLocalTime { get; set; } = "12:30";
    public bool SyncOnStartup { get; set; } = true;
    public int HttpTimeoutSeconds { get; set; } = 30;
}
