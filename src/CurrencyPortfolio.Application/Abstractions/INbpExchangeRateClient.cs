using CurrencyPortfolio.Domain.ExchangeRates;

namespace CurrencyPortfolio.Application.Abstractions;

public interface INbpExchangeRateClient
{
    Task<ExchangeRateTable?> FetchLatestTableBAsync(CancellationToken cancellationToken = default);
}
