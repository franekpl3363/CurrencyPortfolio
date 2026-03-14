using CurrencyPortfolio.Application.Abstractions;
using CurrencyPortfolio.Domain.Wallets;
using Microsoft.EntityFrameworkCore;

namespace CurrencyPortfolio.Application.Wallets;

public sealed class GetWalletsHandler
{
    private readonly ICurrencyPortfolioDbContext _dbContext;

    public GetWalletsHandler(ICurrencyPortfolioDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<List<Wallet>> HandleAsync(GetWalletsQuery query, CancellationToken cancellationToken = default)
    {
        return await _dbContext.Wallets
            .Include(w => w.Balances)
            .OrderBy(w => w.Name)
            .ToListAsync(cancellationToken);
    }
}
