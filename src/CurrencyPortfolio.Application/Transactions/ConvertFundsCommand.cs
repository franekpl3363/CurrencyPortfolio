namespace CurrencyPortfolio.Application.Transactions;

public record ConvertFundsCommand(Guid WalletId, string SourceCurrencyCode, string TargetCurrencyCode, decimal Amount);
