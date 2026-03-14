using CurrencyPortfolio.Api.Contracts.ExchangeRates;
using CurrencyPortfolio.Application.ExchangeRates;
using Microsoft.AspNetCore.Mvc;

namespace CurrencyPortfolio.Api.Controllers;

/// <summary>
/// Endpoints for retrieving synchronized NBP exchange rates.
/// </summary>
[ApiController]
[Route("api/exchange-rates")]
public class ExchangeRatesController : ControllerBase
{
    private readonly GetLatestExchangeRateTableHandler _handler;

    public ExchangeRatesController(GetLatestExchangeRateTableHandler handler)
    {
        _handler = handler;
    }

    /// <summary>
    /// Returns the latest stored NBP Table B exchange rates.
    /// </summary>
    /// <response code="200">Latest exchange-rate publication.</response>
    /// <response code="404">No rates have been synchronized yet.</response>
    [HttpGet("latest")]
    [ProducesResponseType(typeof(LatestExchangeRateTableResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetLatest(CancellationToken cancellationToken)
    {
        var table = await _handler.HandleAsync(new GetLatestExchangeRateTableQuery(), cancellationToken);

        if (table is null)
        {
            return Problem(
                title: "No exchange rates available.",
                detail: "No exchange rate tables have been synchronized yet.",
                statusCode: StatusCodes.Status404NotFound);
        }

        var response = new LatestExchangeRateTableResponse
        {
            TableNumber = table.TableNumber,
            EffectiveDate = table.EffectiveDate.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture),
            Rates = table.Rates.Select(r => new ExchangeRateResponse
            {
                CurrencyCode = r.CurrencyCode,
                CurrencyName = r.CurrencyName,
                MidRate = r.MidRate
            }).ToList()
        };

        return Ok(response);
    }
}
