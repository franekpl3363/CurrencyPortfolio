namespace CurrencyPortfolio.Application.Transactions;

public record DepositFundsCommand(Guid WalletId, string CurrencyCode, decimal Amount);
