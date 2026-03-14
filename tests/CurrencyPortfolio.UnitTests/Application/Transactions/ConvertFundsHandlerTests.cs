using CurrencyPortfolio.Application.Abstractions;
using CurrencyPortfolio.Application.Transactions;
using CurrencyPortfolio.Domain.ExchangeRates;
using CurrencyPortfolio.Domain.Transactions;
using CurrencyPortfolio.Domain.Wallets;
using CurrencyPortfolio.Infrastructure.Persistence;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;

namespace CurrencyPortfolio.UnitTests.Application.Transactions;

public class ConvertFundsHandlerTests : IDisposable
{
    private readonly CurrencyPortfolioDbContext _dbContext;
    private readonly ConvertFundsHandler _handler;

    public ConvertFundsHandlerTests()
    {
        var options = new DbContextOptionsBuilder<CurrencyPortfolioDbContext>()
            .UseSqlite("Data Source=:memory:")
            .Options;

        _dbContext = new CurrencyPortfolioDbContext(options);
        _dbContext.Database.OpenConnection();
        _dbContext.Database.EnsureCreated();

        _handler = new ConvertFundsHandler(_dbContext, new FakeDateTimeProvider());
    }

    [Fact]
    public async Task HandleAsync_UsdToEur_CalculatesCorrectly()
    {
        // USD rate = 4.0512, EUR rate = 4.3210
        // Convert 100 USD -> EUR: 100 * 4.0512 / 4.3210 = 93.7537... -> rounded to 93.7538 (banker's rounding 4dp)
        var wallet = await SeedWalletWithBalanceAndRates("USD", 200m);

        var result = await _handler.HandleAsync(
            new ConvertFundsCommand(wallet.Id, "USD", "EUR", 100m));

        result.TransactionId.Should().NotBeEmpty();
        var sourceBalance = await _dbContext.WalletBalances
            .FirstAsync(b => b.WalletId == wallet.Id && b.CurrencyCode == "USD");
        sourceBalance.Amount.Should().Be(100m); // 200 - 100

        var targetBalance = await _dbContext.WalletBalances
            .FirstAsync(b => b.WalletId == wallet.Id && b.CurrencyCode == "EUR");
        decimal expectedTarget = Math.Round(100m * 4.0512m / 4.3210m, 4, MidpointRounding.ToEven);
        targetBalance.Amount.Should().Be(expectedTarget);
    }

    [Fact]
    public async Task HandleAsync_UsdToPln_UsesImplicitPlnRate()
    {
        // USD rate = 4.0512, PLN rate = 1.0 (implicit)
        // Convert 100 USD -> PLN: 100 * 4.0512 / 1.0 = 405.12
        var wallet = await SeedWalletWithBalanceAndRates("USD", 200m);

        var result = await _handler.HandleAsync(
            new ConvertFundsCommand(wallet.Id, "USD", "PLN", 100m));

        var plnBalance = await _dbContext.WalletBalances
            .FirstAsync(b => b.WalletId == wallet.Id && b.CurrencyCode == "PLN");
        plnBalance.Amount.Should().Be(405.1200m);
    }

    [Fact]
    public async Task HandleAsync_PlnToUsd_UsesImplicitPlnRate()
    {
        // PLN rate = 1.0, USD rate = 4.0512
        // Convert 100 PLN -> USD: 100 * 1.0 / 4.0512 = 24.6841... -> rounded to 24.6841
        var wallet = await SeedWalletWithBalanceAndRates("PLN", 200m);

        var result = await _handler.HandleAsync(
            new ConvertFundsCommand(wallet.Id, "PLN", "USD", 100m));

        var usdBalance = await _dbContext.WalletBalances
            .FirstAsync(b => b.WalletId == wallet.Id && b.CurrencyCode == "USD");
        decimal expectedTarget = Math.Round(100m * 1.0m / 4.0512m, 4, MidpointRounding.ToEven);
        usdBalance.Amount.Should().Be(expectedTarget);
    }

    [Fact]
    public async Task HandleAsync_SameCurrency_ThrowsArgumentException()
    {
        var wallet = await SeedWalletWithBalanceAndRates("USD", 200m);

        var act = () => _handler.HandleAsync(
            new ConvertFundsCommand(wallet.Id, "USD", "USD", 50m));

        await act.Should().ThrowAsync<ArgumentException>()
            .WithMessage("*must differ*");
    }

    [Fact]
    public async Task HandleAsync_MissingSourceRate_ThrowsKeyNotFoundException()
    {
        var wallet = await SeedWalletWithBalanceAndRates("XYZ", 100m, seedRateForCurrency: false);

        var act = () => _handler.HandleAsync(
            new ConvertFundsCommand(wallet.Id, "XYZ", "USD", 50m));

        await act.Should().ThrowAsync<KeyNotFoundException>()
            .WithMessage("*exchange rate*");
    }

    [Fact]
    public async Task HandleAsync_InsufficientFunds_ThrowsInvalidOperationException()
    {
        var wallet = await SeedWalletWithBalanceAndRates("USD", 50m);

        var act = () => _handler.HandleAsync(
            new ConvertFundsCommand(wallet.Id, "USD", "EUR", 100m));

        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*Insufficient funds*");
    }

    [Fact]
    public async Task HandleAsync_NoRatesAvailable_ThrowsKeyNotFoundException()
    {
        var wallet = Wallet.Create("No Rates", DateTimeOffset.UtcNow);
        var balance = wallet.GetOrCreateBalance("USD");
        balance.Deposit(100m);
        _dbContext.Wallets.Add(wallet);
        await _dbContext.SaveChangesAsync();
        _dbContext.ChangeTracker.Clear();

        var act = () => _handler.HandleAsync(
            new ConvertFundsCommand(wallet.Id, "USD", "EUR", 50m));

        await act.Should().ThrowAsync<KeyNotFoundException>()
            .WithMessage("*No exchange rate tables*");
    }

    [Fact]
    public async Task HandleAsync_CreatesConversionTransactionWithRateSnapshot()
    {
        var wallet = await SeedWalletWithBalanceAndRates("USD", 200m);

        var result = await _handler.HandleAsync(
            new ConvertFundsCommand(wallet.Id, "USD", "EUR", 100m));

        var transaction = await _dbContext.Transactions
            .FirstAsync(t => t.Id == result.TransactionId);
        transaction.Type.Should().Be(TransactionType.Conversion);
        transaction.SourceCurrencyCode.Should().Be("USD");
        transaction.SourceAmount.Should().Be(100m);
        transaction.TargetCurrencyCode.Should().Be("EUR");
        transaction.TargetAmount.Should().NotBeNull();
        transaction.AppliedSourceRate.Should().Be(4.0512m);
        transaction.AppliedTargetRate.Should().Be(4.3210m);
        transaction.ExchangeRateTableId.Should().NotBeNull();
    }

    [Fact]
    public async Task HandleAsync_BankersRounding_AppliedCorrectly()
    {
        // Create rates that will produce a result exactly at the midpoint: 0.00005
        // so banker's rounding kicks in
        var wallet = Wallet.Create("Rounding Test", DateTimeOffset.UtcNow);
        var balance = wallet.GetOrCreateBalance("AAA");
        balance.Deposit(1000m);
        _dbContext.Wallets.Add(wallet);

        var rates = new[]
        {
            ExchangeRate.Create("AAA", "test currency A", 1.00005m),
            ExchangeRate.Create("BBB", "test currency B", 1.00000m)
        };
        var table = ExchangeRateTable.Create("B", "999/B/NBP/2026", new DateOnly(2026, 3, 11),
            DateTimeOffset.UtcNow, rates);
        _dbContext.ExchangeRateTables.Add(table);
        await _dbContext.SaveChangesAsync();
        _dbContext.ChangeTracker.Clear();

        var result = await _handler.HandleAsync(
            new ConvertFundsCommand(wallet.Id, "AAA", "BBB", 100m));

        var targetBalance = await _dbContext.WalletBalances
            .FirstAsync(b => b.WalletId == wallet.Id && b.CurrencyCode == "BBB");
        // 100 * 1.00005 / 1.00000 = 100.005 -> banker's rounding -> 100.0050
        decimal expected = Math.Round(100m * 1.00005m / 1.00000m, 4, MidpointRounding.ToEven);
        targetBalance.Amount.Should().Be(expected);
    }

    private async Task<Wallet> SeedWalletWithBalanceAndRates(
        string currencyCode, decimal amount, bool seedRateForCurrency = true)
    {
        var wallet = Wallet.Create("Test Wallet", DateTimeOffset.UtcNow);
        var balance = wallet.GetOrCreateBalance(currencyCode);
        balance.Deposit(amount);
        _dbContext.Wallets.Add(wallet);

        var rateList = new List<ExchangeRate>
        {
            ExchangeRate.Create("USD", "dolar amerykański", 4.0512m),
            ExchangeRate.Create("EUR", "euro", 4.3210m)
        };

        if (seedRateForCurrency && currencyCode != "USD" && currencyCode != "EUR" && currencyCode != "PLN")
        {
            rateList.Add(ExchangeRate.Create(currencyCode, "test currency", 1.0000m));
        }

        var table = ExchangeRateTable.Create("B", "010/B/NBP/2026", new DateOnly(2026, 3, 11),
            DateTimeOffset.UtcNow, rateList);
        _dbContext.ExchangeRateTables.Add(table);

        await _dbContext.SaveChangesAsync();
        _dbContext.ChangeTracker.Clear();
        return wallet;
    }

    public void Dispose()
    {
        _dbContext.Database.CloseConnection();
        _dbContext.Dispose();
        GC.SuppressFinalize(this);
    }

    private sealed class FakeDateTimeProvider : IDateTimeProvider
    {
        public DateTimeOffset UtcNow => new(2026, 3, 14, 12, 0, 0, TimeSpan.Zero);
    }
}
