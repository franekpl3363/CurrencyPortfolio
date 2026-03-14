namespace CurrencyPortfolio.Api.Contracts.Transactions;

public sealed class TransactionResponse
{
    public required Guid Id { get; init; }
    public required string Type { get; init; }
    public required DateTimeOffset ExecutedAtUtc { get; init; }
    public string? SourceCurrencyCode { get; init; }
    public decimal? SourceAmount { get; init; }
    public string? TargetCurrencyCode { get; init; }
    public decimal? TargetAmount { get; init; }
    public decimal? AppliedSourceRate { get; init; }
    public decimal? AppliedTargetRate { get; init; }
}
