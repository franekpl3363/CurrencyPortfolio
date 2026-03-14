using CurrencyPortfolio.Application.Abstractions;
using CurrencyPortfolio.Domain.Wallets;
using Microsoft.EntityFrameworkCore;


namespace CurrencyPortfolio.Application.Wallets;

public sealed class CreateWalletHandler
{
    private readonly ICurrencyPortfolioDbContext _dbContext;
    private readonly IDateTimeProvider _dateTimeProvider;

    public CreateWalletHandler(
        ICurrencyPortfolioDbContext dbContext,
        IDateTimeProvider dateTimeProvider)
    {
        _dbContext = dbContext;
        _dateTimeProvider = dateTimeProvider;
    }

    public async Task<Wallet> HandleAsync(CreateWalletCommand command, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(command.Name);

        string trimmedName = command.Name.Trim();

        bool nameExists = await _dbContext.Wallets
            .AnyAsync(w => w.Name == trimmedName, cancellationToken);

        if (nameExists)
        {
            throw new DuplicateWalletNameException(trimmedName);
        }

        var wallet = Wallet.Create(trimmedName, _dateTimeProvider.UtcNow);

        _dbContext.Wallets.Add(wallet);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return wallet;
    }
}
