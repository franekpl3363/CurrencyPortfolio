namespace CurrencyPortfolio.Domain.ValueObjects;

public sealed class MoneyAmount : IEquatable<MoneyAmount>, IComparable<MoneyAmount>
{
    public const int ConversionScale = 4;
    public static readonly MidpointRounding RoundingMode = MidpointRounding.ToEven;

    public decimal Value { get; }

    private MoneyAmount(decimal value)
    {
        Value = value;
    }

    public static MoneyAmount Create(decimal amount)
    {
        if (amount <= 0)
        {
            throw new ArgumentException("Amount must be positive.", nameof(amount));
        }

        return new MoneyAmount(amount);
    }

    public static MoneyAmount Zero() => new(0m);

    public static MoneyAmount FromStoredValue(decimal amount) => new(amount);

    public static MoneyAmount RoundConversionResult(decimal rawResult)
    {
        decimal rounded = Math.Round(rawResult, ConversionScale, RoundingMode);
        return new MoneyAmount(rounded);
    }

    public MoneyAmount Add(MoneyAmount other) => new(Value + other.Value);

    public MoneyAmount Subtract(MoneyAmount other)
    {
        decimal result = Value - other.Value;
        if (result < 0)
        {
            throw new InvalidOperationException("Subtraction would result in a negative amount.");
        }

        return new MoneyAmount(result);
    }

    public bool Equals(MoneyAmount? other) => other is not null && Value == other.Value;
    public override bool Equals(object? obj) => Equals(obj as MoneyAmount);
    public override int GetHashCode() => Value.GetHashCode();
    public override string ToString() => Value.ToString("F4", System.Globalization.CultureInfo.InvariantCulture);

    public int CompareTo(MoneyAmount? other) =>
        other is null ? 1 : Value.CompareTo(other.Value);

    public static bool operator ==(MoneyAmount? left, MoneyAmount? right) =>
        left is null ? right is null : left.Equals(right);

    public static bool operator !=(MoneyAmount? left, MoneyAmount? right) => !(left == right);
    public static bool operator <(MoneyAmount left, MoneyAmount right) => left.CompareTo(right) < 0;
    public static bool operator >(MoneyAmount left, MoneyAmount right) => left.CompareTo(right) > 0;
    public static bool operator <=(MoneyAmount left, MoneyAmount right) => left.CompareTo(right) <= 0;
    public static bool operator >=(MoneyAmount left, MoneyAmount right) => left.CompareTo(right) >= 0;
}
