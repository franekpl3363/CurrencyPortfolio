using CurrencyPortfolio.Api.Contracts.Wallets;
using CurrencyPortfolio.Application.Wallets;
using CurrencyPortfolio.Domain.Wallets;
using Microsoft.AspNetCore.Mvc;


namespace CurrencyPortfolio.Api.Controllers;

/// <summary>
/// Endpoints for wallet lifecycle management.
/// </summary>
[ApiController]
[Route("api/wallets")]
public class WalletsController : ControllerBase
{
    private readonly CreateWalletHandler _createHandler;
    private readonly GetWalletByIdHandler _getByIdHandler;
    private readonly GetWalletsHandler _getWalletsHandler;

    public WalletsController(
        CreateWalletHandler createHandler,
        GetWalletByIdHandler getByIdHandler,
        GetWalletsHandler getWalletsHandler)
    {
        _createHandler = createHandler;
        _getByIdHandler = getByIdHandler;
        _getWalletsHandler = getWalletsHandler;
    }

    /// <summary>Create a uniquely named wallet.</summary>
    [HttpPost]
    [ProducesResponseType(typeof(WalletResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Create([FromBody] CreateWalletRequest request, CancellationToken cancellationToken)
    {
        Wallet wallet;
        try
        {
            wallet = await _createHandler.HandleAsync(new CreateWalletCommand(request.Name), cancellationToken);
        }
        catch (DuplicateWalletNameException ex)
        {
            return Problem(
                title: "Wallet name conflict.",
                detail: ex.Message,
                statusCode: StatusCodes.Status409Conflict);
        }
        catch (ArgumentException ex)
        {
            return Problem(
                title: "Invalid wallet name.",
                detail: ex.Message,
                statusCode: StatusCodes.Status400BadRequest);
        }

        return CreatedAtAction(nameof(GetById), new { walletId = wallet.Id }, MapToResponse(wallet));
    }

    /// <summary>Get one wallet with its current balances.</summary>
    [HttpGet("{walletId:guid}")]
    [ProducesResponseType(typeof(WalletResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid walletId, CancellationToken cancellationToken)
    {
        var wallet = await _getByIdHandler.HandleAsync(new GetWalletByIdQuery(walletId), cancellationToken);

        if (wallet is null)
        {
            return Problem(
                title: "Wallet not found.",
                detail: $"No wallet with ID '{walletId}' was found.",
                statusCode: StatusCodes.Status404NotFound);
        }

        return Ok(MapToResponse(wallet));
    }

    /// <summary>List all wallets with current balances.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(List<WalletResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll(CancellationToken cancellationToken)
    {
        var wallets = await _getWalletsHandler.HandleAsync(new GetWalletsQuery(), cancellationToken);

        return Ok(wallets.Select(MapToResponse).ToList());
    }

    private static WalletResponse MapToResponse(Wallet wallet)
    {
        return new WalletResponse
        {
            Id = wallet.Id,
            Name = wallet.Name,
            Balances = wallet.Balances.Select(b => new WalletBalanceResponse
            {
                CurrencyCode = b.CurrencyCode,
                Amount = b.Amount
            }).ToList()
        };
    }
}
