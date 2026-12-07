using CustomerPetPortal.API.Application.DTOs;
using CustomerPetPortal.API.Application.Services;
using Microsoft.AspNetCore.Mvc;

namespace CustomerPetPortal.API.Controllers;

[ApiController]
[Route("api/policies")]
[Produces("application/json")]
public class PoliciesController(IPolicyService policyService) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType(typeof(PolicyDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<PolicyDto>> Create([FromBody] CreatePolicyDto dto, CancellationToken ct)
    {
        var created = await policyService.CreatePolicyAsync(dto, ct);
        return CreatedAtAction(nameof(GetByNumber), new { policyNumber = created.PolicyNumber }, created);
    }

    [HttpGet]
    [ProducesResponseType(typeof(PagedResult<PolicyDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<PolicyDto>>> Search([FromQuery] PolicySearchQuery query, CancellationToken ct) =>
        Ok(await policyService.SearchPoliciesAsync(query, ct));

    [HttpGet("expiring")]
    [ProducesResponseType(typeof(IReadOnlyList<PolicyDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<PolicyDto>>> Expiring(CancellationToken ct) =>
        Ok(await policyService.GetExpiringPoliciesAsync(ct));

    [HttpGet("dashboard")]
    [ProducesResponseType(typeof(PolicyDashboardDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<PolicyDashboardDto>> Dashboard(CancellationToken ct) =>
        Ok(await policyService.GetDashboardAsync(ct));

    [HttpGet("{policyNumber}")]
    [ProducesResponseType(typeof(PolicyDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PolicyDto>> GetByNumber(string policyNumber, CancellationToken ct) =>
        Ok(await policyService.GetPolicyByNumberAsync(policyNumber, ct));

    [HttpPut("{policyNumber}")]
    [ProducesResponseType(typeof(PolicyDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<PolicyDto>> Update(string policyNumber, [FromBody] UpdatePolicyDto dto, CancellationToken ct) =>
        Ok(await policyService.UpdatePolicyAsync(policyNumber, dto, ct));

    [HttpPost("{policyNumber}/renew")]
    [ProducesResponseType(typeof(PolicyDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PolicyDto>> Renew(string policyNumber, [FromBody] RenewPolicyDto dto, CancellationToken ct) =>
        Ok(await policyService.RenewPolicyAsync(policyNumber, dto, ct));

    [HttpPost("{policyNumber}/cancel")]
    [ProducesResponseType(typeof(PolicyDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PolicyDto>> Cancel(string policyNumber, [FromBody] CancelPolicyDto dto, CancellationToken ct) =>
        Ok(await policyService.CancelPolicyAsync(policyNumber, dto, ct));
}
