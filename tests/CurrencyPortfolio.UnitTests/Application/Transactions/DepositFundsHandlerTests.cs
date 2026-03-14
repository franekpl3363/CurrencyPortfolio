using CurrencyPortfolio.Application.Abstractions;
using CurrencyPortfolio.Application.Transactions;
using CurrencyPortfolio.Domain.ExchangeRates;
using CurrencyPortfolio.Domain.Transactions;
using CurrencyPortfolio.Domain.Wallets;
using CurrencyPortfolio.Infrastructure.Persistence;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace CurrencyPortfolio.UnitTests.Application.Transactions;

public class DepositFundsHandlerTests : IDisposable
{
    private readonly CurrencyPortfolioDbContext _dbContext;
    private readonly DepositFundsHandler _handler;

    public DepositFundsHandlerTests()
    {
        var options = new DbContextOptionsBuilder<CurrencyPortfolioDbContext>()
            .UseSqlite("Data Source=:memory:")
            .Options;

        _dbContext = new CurrencyPortfolioDbContext(options);
        _dbContext.Database.OpenConnection();
        _dbContext.Database.EnsureCreated();

        _handler = new DepositFundsHandler(_dbContext, new FakeDateTimeProvider());
    }

    [Fact]
    public async Task HandleAsync_WithValidDeposit_UpdatesBalanceAndCreatesTransaction()
    {
        var wallet = await SeedWalletWithRates();

        var result = await _handler.HandleAsync(new DepositFundsCommand(wallet.Id, "USD", 100m));

        result.TransactionId.Should().NotBeEmpty();
        result.WalletId.Should().Be(wallet.Id);

        var updatedWallet = await _dbContext.Wallets.Include(w => w.Balances)
            .FirstAsync(w => w.Id == wallet.Id);
        updatedWallet.Balances.Should().ContainSingle(b => b.CurrencyCode == "USD" && b.Amount == 100m);
    }

    [Fact]
    public async Task HandleAsync_WithPlnDeposit_AcceptedWithoutRateCheck()
    {
        var wallet = Wallet.Create("PLN Wallet", DateTimeOffset.UtcNow);
        _dbContext.Wallets.Add(wallet);
        await _dbContext.SaveChangesAsync();

        var result = await _handler.HandleAsync(new DepositFundsCommand(wallet.Id, "PLN", 500m));

        result.TransactionId.Should().NotBeEmpty();
        var balance = await _dbContext.WalletBalances
            .FirstAsync(b => b.WalletId == wallet.Id && b.CurrencyCode == "PLN");
        balance.Amount.Should().Be(500m);
    }

    [Fact]
    public async Task HandleAsync_WithLowercaseCurrency_NormalizesToUppercase()
    {
        var wallet = await SeedWalletWithRates();

        await _handler.HandleAsync(new DepositFundsCommand(wallet.Id, "usd", 50m));

        var balance = await _dbContext.WalletBalances
            .FirstAsync(b => b.WalletId == wallet.Id && b.CurrencyCode == "USD");
        balance.Amount.Should().Be(50m);
    }

    [Fact]
    public async Task HandleAsync_WithUnsupportedCurrency_ThrowsArgumentException()
    {
        var wallet = Wallet.Create("Test", DateTimeOffset.UtcNow);
        _dbContext.Wallets.Add(wallet);
        await _dbContext.SaveChangesAsync();

        var act = () => _handler.HandleAsync(new DepositFundsCommand(wallet.Id, "XYZ", 100m));

        await act.Should().ThrowAsync<ArgumentException>()
            .WithMessage("*not supported*");
    }

    [Fact]
    public async Task HandleAsync_WithNonExistingWallet_ThrowsKeyNotFoundException()
    {
        var act = () => _handler.HandleAsync(new DepositFundsCommand(Guid.NewGuid(), "PLN", 100m));

        await act.Should().ThrowAsync<KeyNotFoundException>();
    }

    [Fact]
    public async Task HandleAsync_WithZeroAmount_ThrowsArgumentException()
    {
        var wallet = await SeedWalletWithRates();

        var act = () => _handler.HandleAsync(new DepositFundsCommand(wallet.Id, "USD", 0m));

        await act.Should().ThrowAsync<ArgumentException>()
            .WithMessage("*positive*");
    }

    [Fact]
    public async Task HandleAsync_WithNegativeAmount_ThrowsArgumentException()
    {
        var wallet = await SeedWalletWithRates();

        var act = () => _handler.HandleAsync(new DepositFundsCommand(wallet.Id, "USD", -10m));

        await act.Should().ThrowAsync<ArgumentException>();
    }

    [Fact]
    public async Task HandleAsync_CreatesTransactionRecord()
    {
        var wallet = await SeedWalletWithRates();

        var result = await _handler.HandleAsync(new DepositFundsCommand(wallet.Id, "USD", 75.50m));

        var transaction = await _dbContext.Transactions
            .FirstAsync(t => t.Id == result.TransactionId);
        transaction.Type.Should().Be(TransactionType.Deposit);
        transaction.SourceCurrencyCode.Should().Be("USD");
        transaction.SourceAmount.Should().Be(75.50m);
        transaction.TargetCurrencyCode.Should().BeNull();
        transaction.TargetAmount.Should().BeNull();
    }

    [Fact]
    public async Task HandleAsync_MultipleDeposits_AccumulatesBalance()
    {
        var wallet = await SeedWalletWithRates();

        await _handler.HandleAsync(new DepositFundsCommand(wallet.Id, "USD", 100m));
        await _handler.HandleAsync(new DepositFundsCommand(wallet.Id, "USD", 50m));

        var balance = await _dbContext.WalletBalances
            .FirstAsync(b => b.WalletId == wallet.Id && b.CurrencyCode == "USD");
        balance.Amount.Should().Be(150m);
    }

    private async Task<Wallet> SeedWalletWithRates()
    {
        var wallet = Wallet.Create("Test Wallet", DateTimeOffset.UtcNow);
        _dbContext.Wallets.Add(wallet);

        var rates = new[]
        {
            ExchangeRate.Create("USD", "dolar amerykański", 4.0512m),
            ExchangeRate.Create("EUR", "euro", 4.3210m)
        };
        var table = ExchangeRateTable.Create("B", "010/B/NBP/2026", new DateOnly(2026, 3, 11),
            DateTimeOffset.UtcNow, rates);
        _dbContext.ExchangeRateTables.Add(table);

        await _dbContext.SaveChangesAsync();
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
