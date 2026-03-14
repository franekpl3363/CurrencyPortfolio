using CurrencyPortfolio.Infrastructure.Configuration;
using CurrencyPortfolio.Infrastructure.ExchangeRates;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace CurrencyPortfolio.Infrastructure.Scheduling;

public sealed partial class ExchangeRateSyncBackgroundService : BackgroundService
{
    private readonly ExchangeRateSyncService _syncService;
    private readonly ExchangeRateSyncOptions _options;
    private readonly ILogger<ExchangeRateSyncBackgroundService> _logger;

    public ExchangeRateSyncBackgroundService(
        ExchangeRateSyncService syncService,
        IOptions<ExchangeRateSyncOptions> options,
        ILogger<ExchangeRateSyncBackgroundService> logger)
    {
        _syncService = syncService;
        _options = options.Value;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (_options.SyncOnStartup)
        {
            LogStartupSyncBegin(_logger);
            await _syncService.SyncAsync(stoppingToken);
        }

        while (!stoppingToken.IsCancellationRequested)
        {
            var delay = CalculateDelayUntilNextSync();
            LogNextSyncScheduled(_logger, delay);

            try
            {
                await Task.Delay(delay, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }

            await _syncService.SyncAsync(stoppingToken);
        }
    }

    internal TimeSpan CalculateDelayUntilNextSync()
    {
        var timeZone = TimeZoneInfo.FindSystemTimeZoneById(_options.TimeZoneId);
        var nowUtc = DateTimeOffset.UtcNow;
        var nowLocal = TimeZoneInfo.ConvertTime(nowUtc, timeZone);

        if (!TimeOnly.TryParse(_options.ScheduledLocalTime, out var scheduledTime))
        {
            scheduledTime = new TimeOnly(12, 30);
        }

        var todayScheduled = nowLocal.Date + scheduledTime.ToTimeSpan();
        var scheduledLocal = new DateTimeOffset(todayScheduled, timeZone.GetUtcOffset(todayScheduled));

        if (scheduledLocal <= nowUtc)
        {
            var tomorrowScheduled = nowLocal.Date.AddDays(1) + scheduledTime.ToTimeSpan();
            scheduledLocal = new DateTimeOffset(tomorrowScheduled, timeZone.GetUtcOffset(tomorrowScheduled));
        }

        var delay = scheduledLocal - nowUtc;
        return delay > TimeSpan.Zero ? delay : TimeSpan.FromMinutes(1);
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Running exchange rate sync on startup")]
    private static partial void LogStartupSyncBegin(ILogger logger);

    [LoggerMessage(Level = LogLevel.Information, Message = "Next exchange rate sync scheduled in {Delay}")]
    private static partial void LogNextSyncScheduled(ILogger logger, TimeSpan delay);
}
