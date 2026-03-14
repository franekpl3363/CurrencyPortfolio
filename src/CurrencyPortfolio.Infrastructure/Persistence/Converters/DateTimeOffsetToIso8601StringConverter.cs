using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace CurrencyPortfolio.Infrastructure.Persistence.Converters;

public sealed class DateTimeOffsetToIso8601StringConverter()
    : ValueConverter<DateTimeOffset, string>(
        v => v.ToUniversalTime().ToString("O", System.Globalization.CultureInfo.InvariantCulture),
        v => DateTimeOffset.Parse(v, System.Globalization.CultureInfo.InvariantCulture));
