using System.ComponentModel.DataAnnotations;

namespace CurrencyPortfolio.Api.Contracts.Wallets;

public sealed class CreateWalletRequest
{
    [Required]
    [MaxLength(100)]
    public string Name { get; init; } = default!;
}
