using CurrencyPortfolio.Application.Abstractions;
using CurrencyPortfolio.Domain.Wallets;
using Microsoft.EntityFrameworkCore;

namespace CurrencyPortfolio.Application.Wallets;

public sealed class GetWalletByIdHandler
{
    private readonly ICurrencyPortfolioDbContext _dbContext;

    public GetWalletByIdHandler(ICurrencyPortfolioDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<Wallet?> HandleAsync(GetWalletByIdQuery query, CancellationToken cancellationToken = default)
    {
        return await _dbContext.Wallets
            .Include(w => w.Balances)
            .FirstOrDefaultAsync(w => w.Id == query.WalletId, cancellationToken);
    }
}
