using System.Net;
using System.Net.Http.Json;
using CurrencyPortfolio.Api.Contracts.Transactions;
using CurrencyPortfolio.Api.Contracts.Wallets;
using CurrencyPortfolio.Domain.ExchangeRates;
using CurrencyPortfolio.IntegrationTests.Infrastructure;
using FluentAssertions;

namespace CurrencyPortfolio.IntegrationTests.Api;

public class WalletConversionsControllerTests : IDisposable
{
    private readonly CurrencyPortfolioWebApplicationFactory _factory;
    private readonly HttpClient _client;

    public WalletConversionsControllerTests()
    {
        _factory = new CurrencyPortfolioWebApplicationFactory();
        _client = _factory.CreateClient();
    }

    [Fact]
    public async Task Convert_WithValidRequest_Returns200()
    {
        await SeedExchangeRates();
        var walletId = await CreateWalletWithDeposit("Conversion Test", "USD", 200m);

        var request = new ConversionRequest
        {
            SourceCurrencyCode = "USD",
            TargetCurrencyCode = "EUR",
            Amount = 100m
        };
        var response = await _client.PostAsJsonAsync($"/api/wallets/{walletId}/conversions", request);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<WalletOperationResponse>();
        body.Should().NotBeNull();
        body!.TransactionId.Should().NotBeEmpty();
        body.Balances.Should().Contain(b => b.CurrencyCode == "USD" && b.Amount == 100m);
        body.Balances.Should().Contain(b => b.CurrencyCode == "EUR" && b.Amount > 0);
    }

    [Fact]
    public async Task Convert_InsufficientFunds_Returns409()
    {
        await SeedExchangeRates();
        var walletId = await CreateWalletWithDeposit("Insufficient Conv", "USD", 50m);

        var request = new ConversionRequest
        {
            SourceCurrencyCode = "USD",
            TargetCurrencyCode = "EUR",
            Amount = 100m
        };
        var response = await _client.PostAsJsonAsync($"/api/wallets/{walletId}/conversions", request);

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task Convert_NoRatesAvailable_Returns404()
    {
        var walletId = await CreateWalletWithDeposit("No Rates Conv", "PLN", 100m);

        var request = new ConversionRequest
        {
            SourceCurrencyCode = "PLN",
            TargetCurrencyCode = "USD",
            Amount = 50m
        };
        var response = await _client.PostAsJsonAsync($"/api/wallets/{walletId}/conversions", request);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Convert_SameCurrency_Returns400()
    {
        await SeedExchangeRates();
        var walletId = await CreateWalletWithDeposit("Same Currency", "USD", 100m);

        var request = new ConversionRequest
        {
            SourceCurrencyCode = "USD",
            TargetCurrencyCode = "USD",
            Amount = 50m
        };
        var response = await _client.PostAsJsonAsync($"/api/wallets/{walletId}/conversions", request);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    private async Task SeedExchangeRates()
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
    }

    private async Task<Guid> CreateWalletWithDeposit(string name, string currency, decimal amount)
    {
        var createResponse = await _client.PostAsJsonAsync("/api/wallets",
            new CreateWalletRequest { Name = name });
        var wallet = await createResponse.Content.ReadFromJsonAsync<WalletResponse>();

        await _client.PostAsJsonAsync($"/api/wallets/{wallet!.Id}/deposits",
            new DepositRequest { CurrencyCode = currency, Amount = amount });

        return wallet.Id;
    }

    public void Dispose()
    {
        _client.Dispose();
        _factory.Dispose();
        GC.SuppressFinalize(this);
    }
}
