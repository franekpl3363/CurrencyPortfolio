using System.ComponentModel.DataAnnotations;

namespace CurrencyPortfolio.Api.Contracts.Transactions;

public sealed class WithdrawalRequest
{
    [Required]
    [StringLength(3, MinimumLength = 3)]
    public string CurrencyCode { get; init; } = default!;

    [Range(0.0001, double.MaxValue, ErrorMessage = "Amount must be positive.")]
    public decimal Amount { get; init; }
}
