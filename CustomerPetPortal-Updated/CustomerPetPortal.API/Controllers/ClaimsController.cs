using CustomerPetPortal.API.Application.DTOs;
using CustomerPetPortal.API.Application.Services;
using Microsoft.AspNetCore.Mvc;

namespace CustomerPetPortal.API.Controllers;

[ApiController]
[Route("api/claims")]
[Produces("application/json")]
public class ClaimsController(IClaimService claimService) : ControllerBase
{
    [HttpGet("eligibility/{policyNumber}")]
    [ProducesResponseType(typeof(ClaimEligibilityDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ClaimEligibilityDto>> CheckEligibility(
        string policyNumber,
        [FromQuery] DateTime? treatmentDate,
        CancellationToken ct) =>
        Ok(await claimService.CheckEligibilityAsync(policyNumber, treatmentDate, ct));

    [HttpPost]
    [ProducesResponseType(typeof(ClaimDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ClaimDto>> Submit([FromBody] SubmitClaimDto dto, CancellationToken ct)
    {
        var created = await claimService.SubmitClaimAsync(dto, ct);
        return CreatedAtAction(nameof(GetByNumber), new { claimNumber = created.ClaimNumber }, created);
    }

    [HttpGet]
    [ProducesResponseType(typeof(PagedResult<ClaimDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<ClaimDto>>> Search([FromQuery] ClaimSearchQuery query, CancellationToken ct) =>
        Ok(await claimService.SearchClaimsAsync(query, ct));

    [HttpGet("dashboard")]
    [ProducesResponseType(typeof(ClaimDashboardDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<ClaimDashboardDto>> Dashboard(CancellationToken ct) =>
        Ok(await claimService.GetDashboardAsync(ct));

    [HttpGet("reports/monthly")]
    [ProducesResponseType(typeof(IReadOnlyList<MonthlyClaimReportDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<MonthlyClaimReportDto>>> MonthlyReport(CancellationToken ct) =>
        Ok(await claimService.GetMonthlyReportAsync(ct));

    [HttpGet("{claimNumber}")]
    [ProducesResponseType(typeof(ClaimDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ClaimDto>> GetByNumber(string claimNumber, CancellationToken ct) =>
        Ok(await claimService.GetClaimByNumberAsync(claimNumber, ct));

    [HttpPut("{claimNumber}")]
    [ProducesResponseType(typeof(ClaimDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<ClaimDto>> Update(string claimNumber, [FromBody] UpdateClaimDto dto, CancellationToken ct) =>
        Ok(await claimService.UpdateClaimAsync(claimNumber, dto, ct));

    [HttpPost("{claimNumber}/review")]
    [ProducesResponseType(typeof(ClaimDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<ClaimDto>> MoveToReview(string claimNumber, CancellationToken ct) =>
        Ok(await claimService.MoveToReviewAsync(claimNumber, ct));

    [HttpPost("{claimNumber}/approve")]
    [ProducesResponseType(typeof(ClaimDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<ClaimDto>> Approve(string claimNumber, [FromBody] ApproveClaimDto dto, CancellationToken ct) =>
        Ok(await claimService.ApproveClaimAsync(claimNumber, dto, ct));

    [HttpPost("{claimNumber}/reject")]
    [ProducesResponseType(typeof(ClaimDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<ClaimDto>> Reject(string claimNumber, [FromBody] RejectClaimDto dto, CancellationToken ct) =>
        Ok(await claimService.RejectClaimAsync(claimNumber, dto, ct));

    [HttpPost("{claimNumber}/request-info")]
    [ProducesResponseType(typeof(ClaimDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<ClaimDto>> RequestMoreInfo(string claimNumber, [FromBody] RequestMoreInfoDto dto, CancellationToken ct) =>
        Ok(await claimService.RequestMoreInfoAsync(claimNumber, dto, ct));
}
