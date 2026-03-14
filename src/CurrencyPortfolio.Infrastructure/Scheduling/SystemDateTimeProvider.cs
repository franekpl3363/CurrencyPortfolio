using CurrencyPortfolio.Application.Abstractions;

namespace CurrencyPortfolio.Infrastructure.Scheduling;

public class SystemDateTimeProvider : IDateTimeProvider
{
    public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;
}
