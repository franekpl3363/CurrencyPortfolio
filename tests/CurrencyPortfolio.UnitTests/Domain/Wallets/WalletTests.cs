using CurrencyPortfolio.Domain.Wallets;
using FluentAssertions;

namespace CurrencyPortfolio.UnitTests.Domain.Wallets;

public class WalletTests
{
    [Fact]
    public void Create_WithValidName_ReturnsWallet()
    {
        var wallet = Wallet.Create("My Wallet", DateTimeOffset.UtcNow);

        wallet.Name.Should().Be("My Wallet");
        wallet.Id.Should().NotBeEmpty();
        wallet.Balances.Should().BeEmpty();
    }

    [Fact]
    public void Create_WithWhitespaceName_TrimsName()
    {
        var wallet = Wallet.Create("  My Wallet  ", DateTimeOffset.UtcNow);

        wallet.Name.Should().Be("My Wallet");
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Create_WithNullOrWhitespaceName_ThrowsArgumentException(string? name)
    {
        var act = () => Wallet.Create(name!, DateTimeOffset.UtcNow);

        act.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void Create_WithNameExceeding100Characters_ThrowsArgumentException()
    {
        string longName = new string('A', 101);

        var act = () => Wallet.Create(longName, DateTimeOffset.UtcNow);

        act.Should().Throw<ArgumentException>()
            .WithMessage("*100 characters*");
    }

    [Fact]
    public void Create_WithExactly100Characters_Succeeds()
    {
        string name = new string('A', 100);

        var wallet = Wallet.Create(name, DateTimeOffset.UtcNow);

        wallet.Name.Should().HaveLength(100);
    }

    [Fact]
    public void GetOrCreateBalance_WithNewCurrency_CreatesBalance()
    {
        var wallet = Wallet.Create("Test", DateTimeOffset.UtcNow);

        var balance = wallet.GetOrCreateBalance("USD");

        balance.Should().NotBeNull();
        balance.CurrencyCode.Should().Be("USD");
        balance.Amount.Should().Be(0m);
        wallet.Balances.Should().HaveCount(1);
    }

    [Fact]
    public void GetOrCreateBalance_WithExistingCurrency_ReturnsSameBalance()
    {
        var wallet = Wallet.Create("Test", DateTimeOffset.UtcNow);
        var first = wallet.GetOrCreateBalance("USD");

        var second = wallet.GetOrCreateBalance("usd");

        second.Should().BeSameAs(first);
        wallet.Balances.Should().HaveCount(1);
    }

    [Fact]
    public void FindBalance_WithExistingCurrency_ReturnsBalance()
    {
        var wallet = Wallet.Create("Test", DateTimeOffset.UtcNow);
        wallet.GetOrCreateBalance("EUR");

        var found = wallet.FindBalance("eur");

        found.Should().NotBeNull();
        found!.CurrencyCode.Should().Be("EUR");
    }

    [Fact]
    public void FindBalance_WithNonExistingCurrency_ReturnsNull()
    {
        var wallet = Wallet.Create("Test", DateTimeOffset.UtcNow);

        var found = wallet.FindBalance("GBP");

        found.Should().BeNull();
    }

    [Fact]
    public void WalletBalance_Deposit_IncreasesAmount()
    {
        var wallet = Wallet.Create("Test", DateTimeOffset.UtcNow);
        var balance = wallet.GetOrCreateBalance("USD");

        balance.Deposit(100.50m);

        balance.Amount.Should().Be(100.50m);
    }

    [Fact]
    public void WalletBalance_Withdraw_DecreasesAmount()
    {
        var wallet = Wallet.Create("Test", DateTimeOffset.UtcNow);
        var balance = wallet.GetOrCreateBalance("USD");
        balance.Deposit(200m);

        balance.Withdraw(50m);

        balance.Amount.Should().Be(150m);
    }

    [Fact]
    public void WalletBalance_Withdraw_InsufficientFunds_ThrowsInvalidOperationException()
    {
        var wallet = Wallet.Create("Test", DateTimeOffset.UtcNow);
        var balance = wallet.GetOrCreateBalance("USD");
        balance.Deposit(50m);

        var act = () => balance.Withdraw(100m);

        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*Insufficient funds*");
    }
}
