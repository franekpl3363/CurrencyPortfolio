using CurrencyPortfolio.Application.Abstractions;
using CurrencyPortfolio.Domain.ExchangeRates;
using Microsoft.EntityFrameworkCore;

namespace CurrencyPortfolio.Application.ExchangeRates;

public sealed class GetLatestExchangeRateTableHandler
{
    private readonly ICurrencyPortfolioDbContext _dbContext;

    public GetLatestExchangeRateTableHandler(ICurrencyPortfolioDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<ExchangeRateTable?> HandleAsync(
        GetLatestExchangeRateTableQuery query,
        CancellationToken cancellationToken = default)
    {
        return await _dbContext.ExchangeRateTables
            .Include(t => t.Rates)
            .OrderByDescending(t => t.EffectiveDate)
            .ThenByDescending(t => t.FetchedAtUtc)
            .FirstOrDefaultAsync(cancellationToken);
    }
}
