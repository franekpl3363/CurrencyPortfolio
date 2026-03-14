using System.Net;
using System.Net.Http.Json;
using CurrencyPortfolio.Api.Contracts.Wallets;
using CurrencyPortfolio.IntegrationTests.Infrastructure;
using FluentAssertions;

namespace CurrencyPortfolio.IntegrationTests.Api;

public class WalletsControllerTests : IDisposable
{
    private readonly CurrencyPortfolioWebApplicationFactory _factory;
    private readonly HttpClient _client;

    public WalletsControllerTests()
    {
        _factory = new CurrencyPortfolioWebApplicationFactory();
        _client = _factory.CreateClient();
    }

    [Fact]
    public async Task CreateWallet_WithValidName_Returns201()
    {
        var request = new CreateWalletRequest { Name = "Test Wallet" };

        var response = await _client.PostAsJsonAsync("/api/wallets", request);

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var body = await response.Content.ReadFromJsonAsync<WalletResponse>();
        body.Should().NotBeNull();
        body!.Name.Should().Be("Test Wallet");
        body.Id.Should().NotBeEmpty();
        body.Balances.Should().BeEmpty();
        response.Headers.Location.Should().NotBeNull();
    }

    [Fact]
    public async Task CreateWallet_WithDuplicateName_Returns409()
    {
        var request = new CreateWalletRequest { Name = "Duplicate Wallet" };
        await _client.PostAsJsonAsync("/api/wallets", request);

        var response = await _client.PostAsJsonAsync("/api/wallets", request);

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task CreateWallet_WithEmptyName_Returns400()
    {
        var request = new CreateWalletRequest { Name = "" };

        var response = await _client.PostAsJsonAsync("/api/wallets", request);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task GetWallet_WithExistingId_Returns200()
    {
        var createRequest = new CreateWalletRequest { Name = "Get Test Wallet" };
        var createResponse = await _client.PostAsJsonAsync("/api/wallets", createRequest);
        var created = await createResponse.Content.ReadFromJsonAsync<WalletResponse>();

        var response = await _client.GetAsync($"/api/wallets/{created!.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<WalletResponse>();
        body!.Name.Should().Be("Get Test Wallet");
        body.Id.Should().Be(created.Id);
    }

    [Fact]
    public async Task GetWallet_WithNonExistingId_Returns404()
    {
        var response = await _client.GetAsync($"/api/wallets/{Guid.NewGuid()}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task ListWallets_ReturnsAllWallets()
    {
        await _client.PostAsJsonAsync("/api/wallets", new CreateWalletRequest { Name = "Alpha Wallet" });
        await _client.PostAsJsonAsync("/api/wallets", new CreateWalletRequest { Name = "Beta Wallet" });

        var response = await _client.GetAsync("/api/wallets");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var wallets = await response.Content.ReadFromJsonAsync<List<WalletResponse>>();
        wallets.Should().HaveCount(2);
        wallets.Should().NotBeNull();
        wallets!.Select(w => w.Name).Should().Contain("Alpha Wallet")
            .And.Contain("Beta Wallet");
    }

    [Fact]
    public async Task ListWallets_WhenEmpty_ReturnsEmptyList()
    {
        var response = await _client.GetAsync("/api/wallets");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var wallets = await response.Content.ReadFromJsonAsync<List<WalletResponse>>();
        wallets.Should().BeEmpty();
    }

    public void Dispose()
    {
        _client.Dispose();
        _factory.Dispose();
        GC.SuppressFinalize(this);
    }
}
