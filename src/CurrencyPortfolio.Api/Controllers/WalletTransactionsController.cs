using CurrencyPortfolio.Api.Contracts.Transactions;
using CurrencyPortfolio.Api.Contracts.Wallets;
using CurrencyPortfolio.Application.Transactions;
using CurrencyPortfolio.Application.Wallets;
using CurrencyPortfolio.Domain.Transactions;
using CurrencyPortfolio.Domain.Wallets;
using Microsoft.AspNetCore.Mvc;

namespace CurrencyPortfolio.Api.Controllers;

/// <summary>
/// Endpoints for deposits, withdrawals, conversions, and transaction history.
/// </summary>
[ApiController]
[Route("api/wallets/{walletId:guid}")]
public class WalletTransactionsController : ControllerBase
{
    private readonly DepositFundsHandler _depositHandler;
    private readonly WithdrawFundsHandler _withdrawHandler;
    private readonly ConvertFundsHandler _convertHandler;
    private readonly GetWalletTransactionHistoryHandler _transactionHistoryHandler;
    private readonly GetWalletByIdHandler _walletByIdHandler;

    public WalletTransactionsController(
        DepositFundsHandler depositHandler,
        WithdrawFundsHandler withdrawHandler,
        ConvertFundsHandler convertHandler,
        GetWalletTransactionHistoryHandler transactionHistoryHandler,
        GetWalletByIdHandler walletByIdHandler)
    {
        _depositHandler = depositHandler;
        _withdrawHandler = withdrawHandler;
        _convertHandler = convertHandler;
        _transactionHistoryHandler = transactionHistoryHandler;
        _walletByIdHandler = walletByIdHandler;
    }

    /// <summary>Deposit funds into a wallet.</summary>
    [HttpPost("deposits")]
    [ProducesResponseType(typeof(WalletOperationResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Deposit(
        Guid walletId,
        [FromBody] DepositRequest request,
        CancellationToken cancellationToken)
    {
        DepositResult result;
        try
        {
            result = await _depositHandler.HandleAsync(
                new DepositFundsCommand(walletId, request.CurrencyCode, request.Amount),
                cancellationToken);
        }
        catch (KeyNotFoundException ex)
        {
            return Problem(
                title: "Wallet not found.",
                detail: ex.Message,
                statusCode: StatusCodes.Status404NotFound);
        }
        catch (ArgumentException ex)
        {
            return Problem(
                title: "Invalid deposit request.",
                detail: ex.Message,
                statusCode: StatusCodes.Status400BadRequest);
        }

        var wallet = await _walletByIdHandler.HandleAsync(
            new GetWalletByIdQuery(result.WalletId), cancellationToken)
            ?? throw new InvalidOperationException($"Wallet '{result.WalletId}' not found after deposit.");

        return Ok(CreateOperationResponse(result.WalletId, result.TransactionId, wallet));
    }

    /// <summary>Withdraw funds from a wallet.</summary>
    [HttpPost("withdrawals")]
    [ProducesResponseType(typeof(WalletOperationResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Withdraw(
        Guid walletId,
        [FromBody] WithdrawalRequest request,
        CancellationToken cancellationToken)
    {
        WithdrawResult result;
        try
        {
            result = await _withdrawHandler.HandleAsync(
                new WithdrawFundsCommand(walletId, request.CurrencyCode, request.Amount),
                cancellationToken);
        }
        catch (KeyNotFoundException ex)
        {
            return Problem(
                title: "Wallet not found.",
                detail: ex.Message,
                statusCode: StatusCodes.Status404NotFound);
        }
        catch (InvalidOperationException ex)
        {
            return Problem(
                title: "Insufficient funds.",
                detail: ex.Message,
                statusCode: StatusCodes.Status409Conflict);
        }
        catch (ArgumentException ex)
        {
            return Problem(
                title: "Invalid withdrawal request.",
                detail: ex.Message,
                statusCode: StatusCodes.Status400BadRequest);
        }

        var wallet = await _walletByIdHandler.HandleAsync(
            new GetWalletByIdQuery(result.WalletId), cancellationToken)
            ?? throw new InvalidOperationException($"Wallet '{result.WalletId}' not found after withdrawal.");

        return Ok(CreateOperationResponse(result.WalletId, result.TransactionId, wallet));
    }

    /// <summary>Convert funds between currencies via PLN intermediary.</summary>
    [HttpPost("conversions")]
    [ProducesResponseType(typeof(WalletOperationResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Convert(
        Guid walletId,
        [FromBody] ConversionRequest request,
        CancellationToken cancellationToken)
    {
        ConvertResult convertResult;
        try
        {
            convertResult = await _convertHandler.HandleAsync(
                new ConvertFundsCommand(walletId, request.SourceCurrencyCode, request.TargetCurrencyCode, request.Amount),
                cancellationToken);
        }
        catch (KeyNotFoundException ex)
        {
            return Problem(
                title: "Resource not found.",
                detail: ex.Message,
                statusCode: StatusCodes.Status404NotFound);
        }
        catch (InvalidOperationException ex)
        {
            return Problem(
                title: "Insufficient funds.",
                detail: ex.Message,
                statusCode: StatusCodes.Status409Conflict);
        }
        catch (ArgumentException ex)
        {
            return Problem(
                title: "Invalid conversion request.",
                detail: ex.Message,
                statusCode: StatusCodes.Status400BadRequest);
        }

        var wallet = await _walletByIdHandler.HandleAsync(
            new GetWalletByIdQuery(convertResult.WalletId), cancellationToken)
            ?? throw new InvalidOperationException($"Wallet '{convertResult.WalletId}' not found after conversion.");

        return Ok(CreateOperationResponse(convertResult.WalletId, convertResult.TransactionId, wallet));
    }

    /// <summary>Get wallet transaction history.</summary>
    [HttpGet("transactions")]
    [ProducesResponseType(typeof(List<TransactionResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetTransactionHistory(Guid walletId, CancellationToken cancellationToken)
    {
        List<Transaction> transactions;
        try
        {
            transactions = await _transactionHistoryHandler.HandleAsync(
                new GetWalletTransactionHistoryQuery(walletId), cancellationToken);
        }
        catch (KeyNotFoundException ex)
        {
            return Problem(
                title: "Wallet not found.",
                detail: ex.Message,
                statusCode: StatusCodes.Status404NotFound);
        }

        var response = transactions.Select(t => new TransactionResponse
        {
            Id = t.Id,
            Type = t.Type.ToString(),
            ExecutedAtUtc = t.ExecutedAtUtc,
            SourceCurrencyCode = t.SourceCurrencyCode,
            SourceAmount = t.SourceAmount,
            TargetCurrencyCode = t.TargetCurrencyCode,
            TargetAmount = t.TargetAmount,
            AppliedSourceRate = t.AppliedSourceRate,
            AppliedTargetRate = t.AppliedTargetRate
        }).ToList();

        return Ok(response);
    }

    private static WalletOperationResponse CreateOperationResponse(
        Guid walletId,
        Guid transactionId,
        Wallet wallet)
    {
        return new WalletOperationResponse
        {
            WalletId = walletId,
            TransactionId = transactionId,
            Balances = wallet.Balances.Select(b => new WalletBalanceResponse
            {
                CurrencyCode = b.CurrencyCode,
                Amount = b.Amount
            }).ToList()
        };
    }
}
