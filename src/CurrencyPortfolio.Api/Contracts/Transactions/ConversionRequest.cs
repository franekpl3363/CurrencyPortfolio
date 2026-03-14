using System.ComponentModel.DataAnnotations;

namespace CurrencyPortfolio.Api.Contracts.Transactions;

public sealed class ConversionRequest
{
    [Required]
    [StringLength(3, MinimumLength = 3)]
    public string SourceCurrencyCode { get; init; } = default!;

    [Required]
    [StringLength(3, MinimumLength = 3)]
    public string TargetCurrencyCode { get; init; } = default!;

    [Range(0.0001, double.MaxValue, ErrorMessage = "Amount must be positive.")]
    public decimal Amount { get; init; }
}
