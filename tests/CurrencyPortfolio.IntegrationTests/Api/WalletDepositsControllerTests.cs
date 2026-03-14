using System.Net;
using System.Net.Http.Json;
using CurrencyPortfolio.Api.Contracts.Transactions;
using CurrencyPortfolio.Api.Contracts.Wallets;
using CurrencyPortfolio.Domain.ExchangeRates;
using CurrencyPortfolio.IntegrationTests.Infrastructure;
using FluentAssertions;

namespace CurrencyPortfolio.IntegrationTests.Api;

public class WalletDepositsControllerTests : IDisposable
{
    private readonly CurrencyPortfolioWebApplicationFactory _factory;
    private readonly HttpClient _client;

    public WalletDepositsControllerTests()
    {
        _factory = new CurrencyPortfolioWebApplicationFactory();
        _client = _factory.CreateClient();
    }

    [Fact]
    public async Task Deposit_WithValidRequest_Returns200()
    {
        var walletId = await CreateWallet("Deposit Test");
        await SeedExchangeRates();

        var request = new DepositRequest { CurrencyCode = "USD", Amount = 100m };
        var response = await _client.PostAsJsonAsync($"/api/wallets/{walletId}/deposits", request);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<WalletOperationResponse>();
        body.Should().NotBeNull();
        body!.WalletId.Should().Be(walletId);
        body.TransactionId.Should().NotBeEmpty();
        body.Balances.Should().ContainSingle(b => b.CurrencyCode == "USD" && b.Amount == 100m);
    }

    [Fact]
    public async Task Deposit_PlnWithoutRates_Returns200()
    {
        var walletId = await CreateWallet("PLN Deposit");

        var request = new DepositRequest { CurrencyCode = "PLN", Amount = 500m };
        var response = await _client.PostAsJsonAsync($"/api/wallets/{walletId}/deposits", request);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<WalletOperationResponse>();
        body!.Balances.Should().ContainSingle(b => b.CurrencyCode == "PLN" && b.Amount == 500m);
    }

    [Fact]
    public async Task Deposit_UnsupportedCurrency_Returns400()
    {
        var walletId = await CreateWallet("Unsupported Currency");

        var request = new DepositRequest { CurrencyCode = "XYZ", Amount = 100m };
        var response = await _client.PostAsJsonAsync($"/api/wallets/{walletId}/deposits", request);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Deposit_NonExistingWallet_Returns404()
    {
        var request = new DepositRequest { CurrencyCode = "PLN", Amount = 100m };
        var response = await _client.PostAsJsonAsync($"/api/wallets/{Guid.NewGuid()}/deposits", request);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    private async Task<Guid> CreateWallet(string name)
    {
        var response = await _client.PostAsJsonAsync("/api/wallets", new CreateWalletRequest { Name = name });
        var wallet = await response.Content.ReadFromJsonAsync<WalletResponse>();
        return wallet!.Id;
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

    public void Dispose()
    {
        _client.Dispose();
        _factory.Dispose();
        GC.SuppressFinalize(this);
    }
}
