using CustomerPetPortal.API.Application.DTOs;
using CustomerPetPortal.API.Application.Services;
using Microsoft.AspNetCore.Mvc;

namespace CustomerPetPortal.API.Controllers;

[ApiController]
[Route("api/quotes")]
[Produces("application/json")]
public class QuotesController(IQuoteService quoteService) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType(typeof(QuoteDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<QuoteDto>> Create([FromBody] CreateQuoteDto dto, CancellationToken ct)
    {
        var created = await quoteService.CreateQuoteAsync(dto, ct);
        return CreatedAtAction(nameof(GetById), new { id = created.QuoteId }, created);
    }

    [HttpGet]
    [ProducesResponseType(typeof(PagedResult<QuoteDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<QuoteDto>>> Search([FromQuery] QuoteSearchQuery query, CancellationToken ct) =>
        Ok(await quoteService.SearchQuotesAsync(query, ct));

    [HttpGet("dashboard")]
    [ProducesResponseType(typeof(QuoteDashboardDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<QuoteDashboardDto>> Dashboard(CancellationToken ct) =>
        Ok(await quoteService.GetDashboardAsync(ct));

    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(QuoteDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<QuoteDto>> GetById(int id, CancellationToken ct) =>
        Ok(await quoteService.GetQuoteByIdAsync(id, ct));

    [HttpPut("{id:int}")]
    [ProducesResponseType(typeof(QuoteDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<QuoteDto>> Update(int id, [FromBody] UpdateQuoteDto dto, CancellationToken ct) =>
        Ok(await quoteService.UpdateQuoteAsync(id, dto, ct));

    [HttpPost("{id:int}/recalculate")]
    [ProducesResponseType(typeof(QuoteDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<QuoteDto>> Recalculate(int id, CancellationToken ct) =>
        Ok(await quoteService.RecalculateQuoteAsync(id, ct));

    [HttpPut("{id:int}/approve")]
    [HttpPost("{id:int}/approve")]
    [ProducesResponseType(typeof(QuoteDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<QuoteDto>> Approve(int id, [FromBody] ApproveQuoteDto? dto, CancellationToken ct) =>
        Ok(await quoteService.ApproveQuoteAsync(id, dto, ct));

    [HttpPost("{id:int}/convert")]
    [ProducesResponseType(typeof(ConvertQuoteResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<ConvertQuoteResponseDto>> Convert(int id, CancellationToken ct) =>
        Ok(await quoteService.ConvertQuoteAsync(id, ct));

    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Cancel(int id, CancellationToken ct)
    {
        await quoteService.CancelQuoteAsync(id, ct);
        return NoContent();
    }
}
