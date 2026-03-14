using System.Net;
using System.Net.Http.Json;
using CurrencyPortfolio.Api.Contracts.ExchangeRates;
using CurrencyPortfolio.Domain.ExchangeRates;
using CurrencyPortfolio.IntegrationTests.Infrastructure;
using FluentAssertions;

namespace CurrencyPortfolio.IntegrationTests.Api;

public class ExchangeRatesControllerTests : IDisposable
{
    private readonly CurrencyPortfolioWebApplicationFactory _factory;
    private readonly HttpClient _client;

    public ExchangeRatesControllerTests()
    {
        _factory = new CurrencyPortfolioWebApplicationFactory();
        _client = _factory.CreateClient();
    }

    [Fact]
    public async Task GetLatest_WhenNoRatesExist_Returns404()
    {
        var response = await _client.GetAsync("/api/exchange-rates/latest");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task GetLatest_WithStoredRates_Returns200WithRates()
    {
        using var dbContext = _factory.CreateDbContext();

        var rates = new[]
        {
            ExchangeRate.Create("USD", "dolar amerykański", 4.0512m),
            ExchangeRate.Create("EUR", "euro", 4.3210m)
        };
        var table = ExchangeRateTable.Create("B", "010/B/NBP/2026", new DateOnly(2026, 3, 11),
            DateTimeOffset.UtcNow, rates);
        dbContext.ExchangeRateTables.Add(table);
        await dbContext.SaveChangesAsync();

        var response = await _client.GetAsync("/api/exchange-rates/latest");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<LatestExchangeRateTableResponse>();
        body.Should().NotBeNull();
        body!.TableNumber.Should().Be("010/B/NBP/2026");
        body.EffectiveDate.Should().Be("2026-03-11");
        body.Rates.Should().HaveCount(2);
        body.Rates.Should().Contain(r => r.CurrencyCode == "USD" && r.MidRate == 4.0512m);
        body.Rates.Should().Contain(r => r.CurrencyCode == "EUR" && r.MidRate == 4.3210m);
    }

    [Fact]
    public async Task GetLatest_WithMultipleTables_ReturnsLatestByEffectiveDate()
    {
        using var dbContext = _factory.CreateDbContext();

        var oldRates = new[] { ExchangeRate.Create("USD", "dolar amerykański", 3.9000m) };
        var oldTable = ExchangeRateTable.Create("B", "008/B/NBP/2026", new DateOnly(2026, 2, 25),
            DateTimeOffset.UtcNow.AddDays(-14), oldRates);

        var newRates = new[] { ExchangeRate.Create("USD", "dolar amerykański", 4.0512m) };
        var newTable = ExchangeRateTable.Create("B", "010/B/NBP/2026", new DateOnly(2026, 3, 11),
            DateTimeOffset.UtcNow, newRates);

        dbContext.ExchangeRateTables.Add(oldTable);
        dbContext.ExchangeRateTables.Add(newTable);
        await dbContext.SaveChangesAsync();

        var response = await _client.GetAsync("/api/exchange-rates/latest");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<LatestExchangeRateTableResponse>();
        body!.TableNumber.Should().Be("010/B/NBP/2026");
        body.Rates.Should().HaveCount(1);
        body.Rates[0].MidRate.Should().Be(4.0512m);
    }

    public void Dispose()
    {
        _client.Dispose();
        _factory.Dispose();
        GC.SuppressFinalize(this);
    }
}
