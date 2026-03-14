using System.Net.Http.Json;
using CurrencyPortfolio.Application.Abstractions;
using CurrencyPortfolio.Domain.ExchangeRates;
using Microsoft.Extensions.Logging;

namespace CurrencyPortfolio.Infrastructure.ExchangeRates;

public partial class NbpExchangeRateClient : INbpExchangeRateClient
{
    private readonly HttpClient _httpClient;
    private readonly IDateTimeProvider _dateTimeProvider;
    private readonly ILogger<NbpExchangeRateClient> _logger;

    public NbpExchangeRateClient(
        HttpClient httpClient,
        IDateTimeProvider dateTimeProvider,
        ILogger<NbpExchangeRateClient> logger)
    {
        _httpClient = httpClient;
        _dateTimeProvider = dateTimeProvider;
        _logger = logger;
    }

    public async Task<ExchangeRateTable?> FetchLatestTableBAsync(CancellationToken cancellationToken = default)
    {
        const string endpoint = "/api/exchangerates/tables/B/?format=json";

        LogFetchingTableB(_logger, endpoint);

        List<NbpExchangeRateResponse>? response;
        try
        {
            response = await _httpClient.GetFromJsonAsync<List<NbpExchangeRateResponse>>(
                endpoint, cancellationToken);
        }
        catch (HttpRequestException ex)
        {
            LogApiRequestFailed(_logger, ex);
            return null;
        }
        catch (TaskCanceledException ex) when (!cancellationToken.IsCancellationRequested)
        {
            LogApiRequestFailed(_logger, ex);
            return null;
        }

        if (response is not { Count: > 0 })
        {
            LogEmptyResponse(_logger);
            return null;
        }

        var tableData = response[0];

        if (string.IsNullOrWhiteSpace(tableData.No) ||
            string.IsNullOrWhiteSpace(tableData.Table) ||
            string.IsNullOrWhiteSpace(tableData.EffectiveDate) ||
            tableData.Rates is not { Count: > 0 })
        {
            LogMalformedTableData(_logger);
            return null;
        }

        if (!DateOnly.TryParse(tableData.EffectiveDate, out var effectiveDate))
        {
            LogInvalidEffectiveDate(_logger, tableData.EffectiveDate);
            return null;
        }

        var rates = tableData.Rates
            .Where(r => !string.IsNullOrWhiteSpace(r.Code) && r.Mid > 0)
            .Select(r => ExchangeRate.Create(r.Code, r.Currency, r.Mid))
            .ToList();

        if (rates.Count == 0)
        {
            LogNoValidRates(_logger);
            return null;
        }

        var table = ExchangeRateTable.Create(
            tableData.Table,
            tableData.No,
            effectiveDate,
            _dateTimeProvider.UtcNow,
            rates);

        LogTableFetched(_logger, table.TableNumber, table.EffectiveDate, rates.Count);

        return table;
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Fetching latest NBP Table B from {Endpoint}")]
    private static partial void LogFetchingTableB(ILogger logger, string endpoint);

    [LoggerMessage(Level = LogLevel.Warning, Message = "NBP API request failed")]
    private static partial void LogApiRequestFailed(ILogger logger, Exception ex);

    [LoggerMessage(Level = LogLevel.Warning, Message = "NBP API returned empty or null response")]
    private static partial void LogEmptyResponse(ILogger logger);

    [LoggerMessage(Level = LogLevel.Warning, Message = "NBP API returned malformed table data: missing required fields")]
    private static partial void LogMalformedTableData(ILogger logger);

    [LoggerMessage(Level = LogLevel.Warning, Message = "NBP API returned invalid effective date: {Date}")]
    private static partial void LogInvalidEffectiveDate(ILogger logger, string date);

    [LoggerMessage(Level = LogLevel.Warning, Message = "NBP API returned table with no valid rates")]
    private static partial void LogNoValidRates(ILogger logger);

    [LoggerMessage(Level = LogLevel.Information, Message = "Fetched NBP Table B: {TableNumber}, effective {EffectiveDate}, {RateCount} rates")]
    private static partial void LogTableFetched(ILogger logger, string tableNumber, DateOnly effectiveDate, int rateCount);
}
