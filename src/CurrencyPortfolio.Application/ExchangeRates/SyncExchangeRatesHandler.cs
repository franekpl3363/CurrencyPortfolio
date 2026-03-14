using CurrencyPortfolio.Application.Abstractions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CurrencyPortfolio.Application.ExchangeRates;

public sealed partial class SyncExchangeRatesHandler
{
    private readonly INbpExchangeRateClient _nbpClient;
    private readonly ICurrencyPortfolioDbContext _dbContext;
    private readonly ILogger<SyncExchangeRatesHandler> _logger;

    public SyncExchangeRatesHandler(
        INbpExchangeRateClient nbpClient,
        ICurrencyPortfolioDbContext dbContext,
        ILogger<SyncExchangeRatesHandler> logger)
    {
        _nbpClient = nbpClient;
        _dbContext = dbContext;
        _logger = logger;
    }

    public async Task<bool> HandleAsync(SyncExchangeRatesCommand command, CancellationToken cancellationToken = default)
    {
        var table = await _nbpClient.FetchLatestTableBAsync(cancellationToken);

        if (table is null)
        {
            LogFetchReturnedNull(_logger);
            return false;
        }

        bool alreadyExists = await _dbContext.ExchangeRateTables
            .AnyAsync(t => t.TableNumber == table.TableNumber, cancellationToken);

        if (alreadyExists)
        {
            LogTableAlreadyStored(_logger, table.TableNumber);
            return false;
        }

        _dbContext.ExchangeRateTables.Add(table);
        await _dbContext.SaveChangesAsync(cancellationToken);

        LogTableStored(_logger, table.TableNumber, table.Rates.Count);
        return true;
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "NBP client returned no data during sync")]
    private static partial void LogFetchReturnedNull(ILogger logger);

    [LoggerMessage(Level = LogLevel.Information, Message = "Table {TableNumber} already stored, skipping")]
    private static partial void LogTableAlreadyStored(ILogger logger, string tableNumber);

    [LoggerMessage(Level = LogLevel.Information, Message = "Stored exchange rate table {TableNumber} with {RateCount} rates")]
    private static partial void LogTableStored(ILogger logger, string tableNumber, int rateCount);
}
