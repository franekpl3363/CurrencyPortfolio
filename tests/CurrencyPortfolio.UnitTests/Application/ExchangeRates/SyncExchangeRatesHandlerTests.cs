using CurrencyPortfolio.Application.Abstractions;
using CurrencyPortfolio.Application.ExchangeRates;
using CurrencyPortfolio.Domain.ExchangeRates;
using CurrencyPortfolio.Infrastructure.Persistence;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace CurrencyPortfolio.UnitTests.Application.ExchangeRates;

public class SyncExchangeRatesHandlerTests : IDisposable
{
    private readonly CurrencyPortfolioDbContext _dbContext;
    private readonly SyncExchangeRatesHandler _handler;
    private readonly FakeNbpClient _fakeNbpClient;

    public SyncExchangeRatesHandlerTests()
    {
        var options = new DbContextOptionsBuilder<CurrencyPortfolioDbContext>()
            .UseSqlite("Data Source=:memory:")
            .Options;

        _dbContext = new CurrencyPortfolioDbContext(options);
        _dbContext.Database.OpenConnection();
        _dbContext.Database.EnsureCreated();

        _fakeNbpClient = new FakeNbpClient();
        _handler = new SyncExchangeRatesHandler(
            _fakeNbpClient,
            _dbContext,
            NullLogger<SyncExchangeRatesHandler>.Instance);
    }

    [Fact]
    public async Task HandleAsync_WithNewTable_StoresTableAndReturnsTrue()
    {
        var table = CreateSampleTable("001/B/NBP/2026");
        _fakeNbpClient.SetResult(table);

        bool result = await _handler.HandleAsync(new SyncExchangeRatesCommand());

        result.Should().BeTrue();
        var stored = await _dbContext.ExchangeRateTables
            .Include(t => t.Rates)
            .SingleAsync();
        stored.TableNumber.Should().Be("001/B/NBP/2026");
        stored.Rates.Should().HaveCount(2);
    }

    [Fact]
    public async Task HandleAsync_WithDuplicateTable_SkipsAndReturnsFalse()
    {
        var table = CreateSampleTable("001/B/NBP/2026");
        _fakeNbpClient.SetResult(table);
        await _handler.HandleAsync(new SyncExchangeRatesCommand());

        _fakeNbpClient.SetResult(CreateSampleTable("001/B/NBP/2026"));
        bool result = await _handler.HandleAsync(new SyncExchangeRatesCommand());

        result.Should().BeFalse();
        var count = await _dbContext.ExchangeRateTables.CountAsync();
        count.Should().Be(1);
    }

    [Fact]
    public async Task HandleAsync_WhenClientReturnsNull_ReturnsFalse()
    {
        _fakeNbpClient.SetResult(null);

        bool result = await _handler.HandleAsync(new SyncExchangeRatesCommand());

        result.Should().BeFalse();
        var count = await _dbContext.ExchangeRateTables.CountAsync();
        count.Should().Be(0);
    }

    [Fact]
    public async Task HandleAsync_WithMultipleSyncs_StoresOnlyNewTables()
    {
        _fakeNbpClient.SetResult(CreateSampleTable("001/B/NBP/2026"));
        await _handler.HandleAsync(new SyncExchangeRatesCommand());

        _fakeNbpClient.SetResult(CreateSampleTable("002/B/NBP/2026"));
        await _handler.HandleAsync(new SyncExchangeRatesCommand());

        var count = await _dbContext.ExchangeRateTables.CountAsync();
        count.Should().Be(2);
    }

    public void Dispose()
    {
        _dbContext.Database.CloseConnection();
        _dbContext.Dispose();
        GC.SuppressFinalize(this);
    }

    private static ExchangeRateTable CreateSampleTable(string tableNumber)
    {
        var rates = new[]
        {
            ExchangeRate.Create("USD", "dolar amerykański", 4.0512m),
            ExchangeRate.Create("EUR", "euro", 4.3210m)
        };

        return ExchangeRateTable.Create("B", tableNumber, new DateOnly(2026, 3, 12), DateTimeOffset.UtcNow, rates);
    }

    private sealed class FakeNbpClient : INbpExchangeRateClient
    {
        private ExchangeRateTable? _result;

        public void SetResult(ExchangeRateTable? result) => _result = result;

        public Task<ExchangeRateTable?> FetchLatestTableBAsync(CancellationToken cancellationToken = default)
            => Task.FromResult(_result);
    }
}
