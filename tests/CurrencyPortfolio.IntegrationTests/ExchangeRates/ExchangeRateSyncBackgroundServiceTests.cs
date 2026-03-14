using System.Text.Json;
using CurrencyPortfolio.IntegrationTests.Infrastructure;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace CurrencyPortfolio.IntegrationTests.ExchangeRates;

public class ExchangeRateSyncBackgroundServiceTests : IDisposable
{
    private readonly CurrencyPortfolioWebApplicationFactory _factory;

    public ExchangeRateSyncBackgroundServiceTests()
    {
        _factory = new CurrencyPortfolioWebApplicationFactory();
    }

    [Fact]
    public async Task ManualSync_StoresTableInDatabase()
    {
        _factory.FakeNbpHandler.SetupResponse(SampleNbpTableBJson());
        using var scope = _factory.Services.CreateScope();

        var syncService = scope.ServiceProvider
            .GetRequiredService<CurrencyPortfolio.Infrastructure.ExchangeRates.ExchangeRateSyncService>();

        await syncService.SyncAsync();

        using var dbContext = _factory.CreateDbContext();
        var table = await dbContext.ExchangeRateTables
            .Include(t => t.Rates)
            .FirstOrDefaultAsync();

        table.Should().NotBeNull();
        table!.TableNumber.Should().Be("010/B/NBP/2026");
        table.Rates.Should().HaveCountGreaterThan(0);
    }

    [Fact]
    public async Task ManualSync_DuplicateTable_DoesNotCreateDuplicate()
    {
        _factory.FakeNbpHandler.SetupResponse(SampleNbpTableBJson());

        using (var scope1 = _factory.Services.CreateScope())
        {
            var syncService = scope1.ServiceProvider
                .GetRequiredService<CurrencyPortfolio.Infrastructure.ExchangeRates.ExchangeRateSyncService>();
            await syncService.SyncAsync();
        }

        using (var scope2 = _factory.Services.CreateScope())
        {
            var syncService = scope2.ServiceProvider
                .GetRequiredService<CurrencyPortfolio.Infrastructure.ExchangeRates.ExchangeRateSyncService>();
            await syncService.SyncAsync();
        }

        using var dbContext = _factory.CreateDbContext();
        var count = await dbContext.ExchangeRateTables.CountAsync();
        count.Should().Be(1);
    }

    public void Dispose()
    {
        _factory.Dispose();
        GC.SuppressFinalize(this);
    }

    private static string SampleNbpTableBJson()
    {
        var data = new[]
        {
            new
            {
                table = "B",
                no = "010/B/NBP/2026",
                effectiveDate = "2026-03-11",
                rates = new[]
                {
                    new { currency = "dolar amerykański", code = "USD", mid = 4.0512m },
                    new { currency = "euro", code = "EUR", mid = 4.3210m }
                }
            }
        };

        return JsonSerializer.Serialize(data);
    }
}
