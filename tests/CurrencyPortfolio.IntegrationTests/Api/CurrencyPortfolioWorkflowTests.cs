using System.Net;
using System.Net.Http.Json;
using CurrencyPortfolio.Api.Contracts.Transactions;
using CurrencyPortfolio.Api.Contracts.Wallets;
using CurrencyPortfolio.Domain.ExchangeRates;
using CurrencyPortfolio.IntegrationTests.Infrastructure;
using FluentAssertions;

namespace CurrencyPortfolio.IntegrationTests.Api;

public class CurrencyPortfolioWorkflowTests : IDisposable
{
    private readonly CurrencyPortfolioWebApplicationFactory _factory;
    private readonly HttpClient _client;

    public CurrencyPortfolioWorkflowTests()
    {
        _factory = new CurrencyPortfolioWebApplicationFactory();
        _client = _factory.CreateClient();
    }

    [Fact]
    public async Task FullWorkflow_CreateWallet_Deposit_Convert_Withdraw_VerifyHistory()
    {
        // 1. Seed exchange rates
        await SeedExchangeRates();

        // 2. Create a wallet
        var createResponse = await _client.PostAsJsonAsync("/api/wallets",
            new CreateWalletRequest { Name = "E2E Wallet" });
        createResponse.StatusCode.Should().Be(HttpStatusCode.Created);
        var wallet = await createResponse.Content.ReadFromJsonAsync<WalletResponse>();
        wallet.Should().NotBeNull();
        wallet!.Balances.Should().BeEmpty();
        var walletId = wallet.Id;

        // 3. Deposit USD
        var depositResponse = await _client.PostAsJsonAsync($"/api/wallets/{walletId}/deposits",
            new DepositRequest { CurrencyCode = "USD", Amount = 500m });
        depositResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var depositBody = await depositResponse.Content.ReadFromJsonAsync<WalletOperationResponse>();
        depositBody!.Balances.Should().ContainSingle(b => b.CurrencyCode == "USD" && b.Amount == 500m);

        // 4. Deposit PLN (always valid)
        var plnDepositResponse = await _client.PostAsJsonAsync($"/api/wallets/{walletId}/deposits",
            new DepositRequest { CurrencyCode = "PLN", Amount = 1000m });
        plnDepositResponse.StatusCode.Should().Be(HttpStatusCode.OK);

        // 5. Convert 200 USD to EUR
        var convertResponse = await _client.PostAsJsonAsync($"/api/wallets/{walletId}/conversions",
            new ConversionRequest { SourceCurrencyCode = "USD", TargetCurrencyCode = "EUR", Amount = 200m });
        convertResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var convertBody = await convertResponse.Content.ReadFromJsonAsync<WalletOperationResponse>();
        convertBody!.Balances.Should().Contain(b => b.CurrencyCode == "USD" && b.Amount == 300m);
        convertBody.Balances.Should().Contain(b => b.CurrencyCode == "EUR" && b.Amount > 0);

        // 6. Withdraw some PLN
        var withdrawResponse = await _client.PostAsJsonAsync($"/api/wallets/{walletId}/withdrawals",
            new WithdrawalRequest { CurrencyCode = "PLN", Amount = 250m });
        withdrawResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var withdrawBody = await withdrawResponse.Content.ReadFromJsonAsync<WalletOperationResponse>();
        withdrawBody!.Balances.Should().Contain(b => b.CurrencyCode == "PLN" && b.Amount == 750m);

        // 7. Verify wallet state via GET
        var walletResponse = await _client.GetAsync($"/api/wallets/{walletId}");
        walletResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var walletState = await walletResponse.Content.ReadFromJsonAsync<WalletResponse>();
        walletState!.Balances.Should().HaveCount(3); // USD, PLN, EUR
        walletState.Balances.Should().Contain(b => b.CurrencyCode == "USD" && b.Amount == 300m);
        walletState.Balances.Should().Contain(b => b.CurrencyCode == "PLN" && b.Amount == 750m);
        walletState.Balances.Should().Contain(b => b.CurrencyCode == "EUR" && b.Amount > 0);

        // 8. Verify transaction history
        var historyResponse = await _client.GetAsync($"/api/wallets/{walletId}/transactions");
        historyResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var transactions = await historyResponse.Content.ReadFromJsonAsync<List<TransactionResponse>>();
        transactions.Should().HaveCount(4); // Deposit USD, Deposit PLN, Convert, Withdraw
        transactions!.Should().Contain(t => t.Type == "Deposit" && t.SourceCurrencyCode == "USD");
        transactions.Should().Contain(t => t.Type == "Deposit" && t.SourceCurrencyCode == "PLN");
        transactions.Should().Contain(t => t.Type == "Conversion");
        transactions.Should().Contain(t => t.Type == "Withdrawal" && t.SourceCurrencyCode == "PLN");

        // 9. Verify exchange rates endpoint
        var ratesResponse = await _client.GetAsync("/api/exchange-rates/latest");
        ratesResponse.StatusCode.Should().Be(HttpStatusCode.OK);

        // 10. Verify wallet listing
        var listResponse = await _client.GetAsync("/api/wallets");
        listResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var wallets = await listResponse.Content.ReadFromJsonAsync<List<WalletResponse>>();
        wallets.Should().ContainSingle(w => w.Name == "E2E Wallet");

        // 11. Verify insufficient funds
        var overdrawResponse = await _client.PostAsJsonAsync($"/api/wallets/{walletId}/withdrawals",
            new WithdrawalRequest { CurrencyCode = "PLN", Amount = 99999m });
        overdrawResponse.StatusCode.Should().Be(HttpStatusCode.Conflict);

        // 12. Verify health check
        var healthResponse = await _client.GetAsync("/health");
        healthResponse.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    private async Task SeedExchangeRates()
    {
        using var dbContext = _factory.CreateDbContext();
        var rates = new[]
        {
            ExchangeRate.Create("USD", "dolar amerykański", 4.0512m),
            ExchangeRate.Create("EUR", "euro", 4.3210m),
            ExchangeRate.Create("GBP", "funt szterling", 5.0245m)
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
