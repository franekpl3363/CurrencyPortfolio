using System.Net;
using System.Net.Http.Json;
using CurrencyPortfolio.Api.Contracts.Transactions;
using CurrencyPortfolio.Api.Contracts.Wallets;
using CurrencyPortfolio.IntegrationTests.Infrastructure;
using FluentAssertions;

namespace CurrencyPortfolio.IntegrationTests.Api;

public class WalletWithdrawalsControllerTests : IDisposable
{
    private readonly CurrencyPortfolioWebApplicationFactory _factory;
    private readonly HttpClient _client;

    public WalletWithdrawalsControllerTests()
    {
        _factory = new CurrencyPortfolioWebApplicationFactory();
        _client = _factory.CreateClient();
    }

    [Fact]
    public async Task Withdraw_WithSufficientFunds_Returns200()
    {
        var walletId = await CreateWalletWithDeposit("Withdraw Test", "PLN", 200m);

        var request = new WithdrawalRequest { CurrencyCode = "PLN", Amount = 50m };
        var response = await _client.PostAsJsonAsync($"/api/wallets/{walletId}/withdrawals", request);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<WalletOperationResponse>();
        body!.Balances.Should().ContainSingle(b => b.CurrencyCode == "PLN" && b.Amount == 150m);
    }

    [Fact]
    public async Task Withdraw_WithInsufficientFunds_Returns409()
    {
        var walletId = await CreateWalletWithDeposit("Insufficient Test", "PLN", 50m);

        var request = new WithdrawalRequest { CurrencyCode = "PLN", Amount = 100m };
        var response = await _client.PostAsJsonAsync($"/api/wallets/{walletId}/withdrawals", request);

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task Withdraw_ExactBalance_ReturnsZeroBalance()
    {
        var walletId = await CreateWalletWithDeposit("Exact Withdraw", "PLN", 100m);

        var request = new WithdrawalRequest { CurrencyCode = "PLN", Amount = 100m };
        var response = await _client.PostAsJsonAsync($"/api/wallets/{walletId}/withdrawals", request);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<WalletOperationResponse>();
        body!.Balances.Should().ContainSingle(b => b.CurrencyCode == "PLN" && b.Amount == 0m);
    }

    [Fact]
    public async Task Withdraw_NonExistingWallet_Returns404()
    {
        var request = new WithdrawalRequest { CurrencyCode = "PLN", Amount = 10m };
        var response = await _client.PostAsJsonAsync($"/api/wallets/{Guid.NewGuid()}/withdrawals", request);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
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
