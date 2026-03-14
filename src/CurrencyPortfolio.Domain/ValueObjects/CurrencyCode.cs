namespace CurrencyPortfolio.Domain.ValueObjects;

public sealed class CurrencyCode : IEquatable<CurrencyCode>
{
    public const string Pln = "PLN";
    private static readonly int RequiredLength = 3;

    public string Value { get; }

    private CurrencyCode(string value)
    {
        Value = value;
    }

    public static CurrencyCode Create(string code)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(code);

        string normalized = code.Trim().ToUpperInvariant();

        if (normalized.Length != RequiredLength)
        {
            throw new ArgumentException(
                $"Currency code must be exactly {RequiredLength} characters, got '{code}'.",
                nameof(code));
        }

        return new CurrencyCode(normalized);
    }

    public bool IsPln => Value == Pln;

    public bool Equals(CurrencyCode? other) => other is not null && Value == other.Value;
    public override bool Equals(object? obj) => Equals(obj as CurrencyCode);
    public override int GetHashCode() => Value.GetHashCode(StringComparison.Ordinal);
    public override string ToString() => Value;

    public static bool operator ==(CurrencyCode? left, CurrencyCode? right) =>
        left is null ? right is null : left.Equals(right);

    public static bool operator !=(CurrencyCode? left, CurrencyCode? right) => !(left == right);
}
