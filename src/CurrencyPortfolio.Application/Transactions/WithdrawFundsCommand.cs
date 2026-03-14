namespace CurrencyPortfolio.Application.Transactions;

public record WithdrawFundsCommand(Guid WalletId, string CurrencyCode, decimal Amount);
