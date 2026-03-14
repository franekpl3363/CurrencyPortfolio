using CurrencyPortfolio.Application.Abstractions;
using CurrencyPortfolio.Application.Transactions;
using CurrencyPortfolio.Domain.Transactions;
using CurrencyPortfolio.Domain.Wallets;
using CurrencyPortfolio.Infrastructure.Persistence;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;

namespace CurrencyPortfolio.UnitTests.Application.Transactions;

public class WithdrawFundsHandlerTests : IDisposable
{
    private readonly CurrencyPortfolioDbContext _dbContext;
    private readonly WithdrawFundsHandler _handler;

    public WithdrawFundsHandlerTests()
    {
        var options = new DbContextOptionsBuilder<CurrencyPortfolioDbContext>()
            .UseSqlite("Data Source=:memory:")
            .Options;

        _dbContext = new CurrencyPortfolioDbContext(options);
        _dbContext.Database.OpenConnection();
        _dbContext.Database.EnsureCreated();

        _handler = new WithdrawFundsHandler(_dbContext, new FakeDateTimeProvider());
    }

    [Fact]
    public async Task HandleAsync_WithSufficientFunds_WithdrawsSuccessfully()
    {
        var wallet = await SeedWalletWithBalance("PLN", 200m);

        var result = await _handler.HandleAsync(new WithdrawFundsCommand(wallet.Id, "PLN", 50m));

        result.TransactionId.Should().NotBeEmpty();
        var balance = await _dbContext.WalletBalances
            .FirstAsync(b => b.WalletId == wallet.Id && b.CurrencyCode == "PLN");
        balance.Amount.Should().Be(150m);
    }

    [Fact]
    public async Task HandleAsync_WithExactBalance_WithdrawsToZero()
    {
        var wallet = await SeedWalletWithBalance("PLN", 100m);

        await _handler.HandleAsync(new WithdrawFundsCommand(wallet.Id, "PLN", 100m));

        var balance = await _dbContext.WalletBalances
            .FirstAsync(b => b.WalletId == wallet.Id && b.CurrencyCode == "PLN");
        balance.Amount.Should().Be(0m);
    }

    [Fact]
    public async Task HandleAsync_WithInsufficientFunds_ThrowsInvalidOperationException()
    {
        var wallet = await SeedWalletWithBalance("PLN", 50m);

        var act = () => _handler.HandleAsync(new WithdrawFundsCommand(wallet.Id, "PLN", 100m));

        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*Insufficient funds*");
    }

    [Fact]
    public async Task HandleAsync_WithNoCurrencyBalance_ThrowsInvalidOperationException()
    {
        var wallet = await SeedWalletWithBalance("PLN", 100m);

        var act = () => _handler.HandleAsync(new WithdrawFundsCommand(wallet.Id, "USD", 10m));

        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*Insufficient funds*");
    }

    [Fact]
    public async Task HandleAsync_WithNegativeAmount_ThrowsArgumentException()
    {
        var wallet = await SeedWalletWithBalance("PLN", 100m);

        var act = () => _handler.HandleAsync(new WithdrawFundsCommand(wallet.Id, "PLN", -10m));

        await act.Should().ThrowAsync<ArgumentException>();
    }

    [Fact]
    public async Task HandleAsync_WithNonExistingWallet_ThrowsKeyNotFoundException()
    {
        var act = () => _handler.HandleAsync(new WithdrawFundsCommand(Guid.NewGuid(), "PLN", 10m));

        await act.Should().ThrowAsync<KeyNotFoundException>();
    }

    [Fact]
    public async Task HandleAsync_CreatesWithdrawalTransactionRecord()
    {
        var wallet = await SeedWalletWithBalance("PLN", 200m);

        var result = await _handler.HandleAsync(new WithdrawFundsCommand(wallet.Id, "PLN", 75m));

        var transaction = await _dbContext.Transactions
            .FirstAsync(t => t.Id == result.TransactionId);
        transaction.Type.Should().Be(TransactionType.Withdrawal);
        transaction.SourceCurrencyCode.Should().Be("PLN");
        transaction.SourceAmount.Should().Be(75m);
        transaction.TargetCurrencyCode.Should().BeNull();
    }

    private async Task<Wallet> SeedWalletWithBalance(string currencyCode, decimal amount)
    {
        var wallet = Wallet.Create("Test Wallet", DateTimeOffset.UtcNow);
        var balance = wallet.GetOrCreateBalance(currencyCode);
        balance.Deposit(amount);
        _dbContext.Wallets.Add(wallet);
        await _dbContext.SaveChangesAsync();
        // Detach to simulate fresh load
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
