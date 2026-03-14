using CurrencyPortfolio.Application.ExchangeRates;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace CurrencyPortfolio.Infrastructure.ExchangeRates;

public sealed partial class ExchangeRateSyncService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<ExchangeRateSyncService> _logger;

    public ExchangeRateSyncService(
        IServiceScopeFactory scopeFactory,
        ILogger<ExchangeRateSyncService> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    public async Task SyncAsync(CancellationToken cancellationToken = default)
    {
        LogSyncStarted(_logger);

        try
        {
            using var scope = _scopeFactory.CreateScope();
            var handler = scope.ServiceProvider.GetRequiredService<SyncExchangeRatesHandler>();

            bool stored = await handler.HandleAsync(new SyncExchangeRatesCommand(), cancellationToken);

            if (stored)
            {
                LogSyncCompleted(_logger);
            }
            else
            {
                LogSyncNoNewData(_logger);
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            LogSyncFailed(_logger, ex);
        }
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Exchange rate synchronization started")]
    private static partial void LogSyncStarted(ILogger logger);

    [LoggerMessage(Level = LogLevel.Information, Message = "Exchange rate synchronization completed with new data")]
    private static partial void LogSyncCompleted(ILogger logger);

    [LoggerMessage(Level = LogLevel.Information, Message = "Exchange rate synchronization completed, no new data")]
    private static partial void LogSyncNoNewData(ILogger logger);

    [LoggerMessage(Level = LogLevel.Error, Message = "Exchange rate synchronization failed")]
    private static partial void LogSyncFailed(ILogger logger, Exception ex);
}
