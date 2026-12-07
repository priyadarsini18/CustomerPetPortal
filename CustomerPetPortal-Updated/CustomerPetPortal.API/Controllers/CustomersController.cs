using CustomerPetPortal.API.Application.DTOs;
using CustomerPetPortal.API.Application.Services;
using Microsoft.AspNetCore.Mvc;

namespace CustomerPetPortal.API.Controllers;

[ApiController]
[Route("api/customers")]
[Produces("application/json")]
public class CustomersController(
    ICustomerPortalService customerService,
    IClaimService claimService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<CustomerDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<CustomerDto>>> GetAll(CancellationToken ct) =>
        Ok(await customerService.GetCustomersAsync(ct));

    [HttpPost]
    [ProducesResponseType(typeof(CustomerDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<CustomerDto>> Register([FromBody] RegisterCustomerDto dto, CancellationToken ct)
    {
        var created = await customerService.RegisterCustomerAsync(dto, ct);
        return CreatedAtAction(nameof(GetById), new { id = created.CustomerId }, created);
    }

    [HttpPost("login")]
    [ProducesResponseType(typeof(LoginResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<LoginResponseDto>> Login([FromBody] LoginRequestDto dto, CancellationToken ct) =>
        Ok(await customerService.LoginAsync(dto, ct));

    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(CustomerDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CustomerDto>> GetById(int id, CancellationToken ct) =>
        Ok(await customerService.GetCustomerByIdAsync(id, ct));

    [HttpPut("{id:int}")]
    [ProducesResponseType(typeof(CustomerDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<CustomerDto>> UpdateProfile(int id, [FromBody] UpdateCustomerProfileDto dto, CancellationToken ct) =>
        Ok(await customerService.UpdateProfileAsync(id, dto, ct));

    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> DeleteCustomer(int id, CancellationToken ct)
    {
        await customerService.DeleteCustomerAsync(id, ct);
        return NoContent();
    }

    [HttpPost("{id:int}/pets")]
    [ProducesResponseType(typeof(PetDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<PetDto>> AddPet(int id, [FromBody] CreatePetDto dto, CancellationToken ct)
    {
        var created = await customerService.AddPetAsync(id, dto, ct);
        return CreatedAtAction(nameof(GetPets), new { id }, created);
    }

    [HttpGet("{id:int}/pets")]
    [ProducesResponseType(typeof(IReadOnlyList<PetDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<PetDto>>> GetPets(int id, CancellationToken ct) =>
        Ok(await customerService.GetPetsAsync(id, ct));

    [HttpPut("{id:int}/pets/{petId:int}")]
    [ProducesResponseType(typeof(PetDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<PetDto>> UpdatePet(int id, int petId, [FromBody] UpdatePetDto dto, CancellationToken ct) =>
        Ok(await customerService.UpdatePetAsync(id, petId, dto, ct));

    [HttpDelete("{id:int}/pets/{petId:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(PetDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> DeleteOrDeactivatePet(int id, int petId, [FromQuery] bool deactivate = false, CancellationToken ct = default)
    {
        var result = await customerService.DeleteOrDeactivatePetAsync(id, petId, deactivate, ct);
        return result is null ? NoContent() : Ok(result);
    }

    [HttpPost("{id:int}/pets/{petId:int}/deactivate")]
    [ProducesResponseType(typeof(PetDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<PetDto>> DeactivatePet(int id, int petId, CancellationToken ct)
    {
        var result = await customerService.DeleteOrDeactivatePetAsync(id, petId, deactivateOnly: true, ct);
        return Ok(result);
    }

    [HttpGet("{id:int}/dashboard")]
    [ProducesResponseType(typeof(CustomerDashboardDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<CustomerDashboardDto>> GetDashboard(int id, CancellationToken ct) =>
        Ok(await customerService.GetDashboardAsync(id, ct));

    [HttpGet("{id:int}/quotes")]
    [ProducesResponseType(typeof(IReadOnlyList<QuoteDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<QuoteDto>>> GetCustomerQuotes(int id, CancellationToken ct) =>
        Ok(await customerService.GetCustomerQuotesAsync(id, ct));

    [HttpGet("{id:int}/policies")]
    [ProducesResponseType(typeof(IReadOnlyList<CustomerPolicySummaryDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<CustomerPolicySummaryDto>>> GetCustomerPolicies(int id, CancellationToken ct) =>
        Ok(await customerService.GetCustomerPoliciesAsync(id, ct));

    [HttpPost("{id:int}/policies")]
    [ProducesResponseType(typeof(CustomerPolicySummaryDto), StatusCodes.Status201Created)]
    public async Task<ActionResult<CustomerPolicySummaryDto>> CreateCustomerPolicy(int id, [FromBody] CreateCustomerPolicyDto dto, CancellationToken ct)
    {
        var created = await customerService.CreateCustomerPolicyAsync(id, dto, ct);
        return CreatedAtAction(nameof(GetCustomerPolicies), new { id }, created);
    }

    [HttpPut("{id:int}/policies/{policyId:int}/deactivate")]
    [ProducesResponseType(typeof(CustomerPolicySummaryDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<CustomerPolicySummaryDto>> DeactivateCustomerPolicy(int id, int policyId, CancellationToken ct) =>
        Ok(await customerService.DeactivateCustomerPolicyAsync(id, policyId, ct));

    [HttpDelete("{id:int}/policies/{policyId:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DeleteCustomerPolicy(int id, int policyId, CancellationToken ct)
    {
        await customerService.DeleteCustomerPolicyAsync(id, policyId, ct);
        return NoContent();
    }

    [HttpGet("{id:int}/claims")]
    [ProducesResponseType(typeof(IReadOnlyList<CustomerClaimSummaryDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<CustomerClaimSummaryDto>>> GetCustomerClaims(int id, CancellationToken ct) =>
        Ok(await customerService.GetCustomerClaimsAsync(id, ct));

    [HttpPost("{id:int}/claims")]
    [ProducesResponseType(typeof(ClaimDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ClaimDto>> SubmitCustomerClaim(int id, [FromBody] SubmitClaimDto dto, CancellationToken ct)
    {
        var created = await claimService.SubmitCustomerClaimAsync(id, dto, ct);
        return StatusCode(StatusCodes.Status201Created, created);
    }
}
