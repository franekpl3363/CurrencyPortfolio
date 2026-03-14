using System.Net;
using System.Net.Http.Json;
using CurrencyPortfolio.Api.Contracts.Transactions;
using CurrencyPortfolio.Api.Contracts.Wallets;
using CurrencyPortfolio.IntegrationTests.Infrastructure;
using FluentAssertions;

namespace CurrencyPortfolio.IntegrationTests.Api;

public class WalletTransactionHistoryControllerTests : IDisposable
{
    private readonly CurrencyPortfolioWebApplicationFactory _factory;
    private readonly HttpClient _client;

    public WalletTransactionHistoryControllerTests()
    {
        _factory = new CurrencyPortfolioWebApplicationFactory();
        _client = _factory.CreateClient();
    }

    [Fact]
    public async Task GetTransactions_ForExistingWallet_ReturnsHistory()
    {
        var walletId = await CreateWallet("History Test");

        await _client.PostAsJsonAsync($"/api/wallets/{walletId}/deposits",
            new DepositRequest { CurrencyCode = "PLN", Amount = 100m });
        await _client.PostAsJsonAsync($"/api/wallets/{walletId}/deposits",
            new DepositRequest { CurrencyCode = "PLN", Amount = 50m });

        var response = await _client.GetAsync($"/api/wallets/{walletId}/transactions");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var transactions = await response.Content.ReadFromJsonAsync<List<TransactionResponse>>();
        transactions.Should().HaveCount(2);
        transactions!.Should().OnlyContain(t => t.Type == "Deposit");
    }

    [Fact]
    public async Task GetTransactions_ForNonExistingWallet_Returns404()
    {
        var response = await _client.GetAsync($"/api/wallets/{Guid.NewGuid()}/transactions");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task GetTransactions_ForEmptyWallet_ReturnsEmptyList()
    {
        var walletId = await CreateWallet("Empty Wallet");

        var response = await _client.GetAsync($"/api/wallets/{walletId}/transactions");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var transactions = await response.Content.ReadFromJsonAsync<List<TransactionResponse>>();
        transactions.Should().BeEmpty();
    }

    private async Task<Guid> CreateWallet(string name)
    {
        var response = await _client.PostAsJsonAsync("/api/wallets", new CreateWalletRequest { Name = name });
        var wallet = await response.Content.ReadFromJsonAsync<WalletResponse>();
        return wallet!.Id;
    }

    public void Dispose()
    {
        _client.Dispose();
        _factory.Dispose();
        GC.SuppressFinalize(this);
    }
}
