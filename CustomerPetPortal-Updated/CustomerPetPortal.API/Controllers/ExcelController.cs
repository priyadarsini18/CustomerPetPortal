using CustomerPetPortal.API.Application.Exceptions;
using CustomerPetPortal.API.Application.Services;
using Microsoft.AspNetCore.Mvc;

namespace CustomerPetPortal.API.Controllers;

[ApiController]
[Route("api/excel")]
public class ExcelController(IExcelWorkbookService excelService) : ControllerBase
{
    private const string ExcelContentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

    [HttpPost("quotes/import")]
    [ProducesResponseType(typeof(ExcelImportResultDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<ExcelImportResultDto>> ImportQuotes(IFormFile file, CancellationToken ct)
    {
        ValidateFile(file);
        await using var stream = file.OpenReadStream();
        return Ok(await excelService.ImportQuotesAsync(stream, ct));
    }

    [HttpGet("quotes/export")]
    public async Task<IActionResult> ExportQuotes(CancellationToken ct) =>
        File(await excelService.ExportQuotesAsync(ct), ExcelContentType, "quotes-export.xlsx");

    [HttpPost("policies/import")]
    [ProducesResponseType(typeof(ExcelImportResultDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<ExcelImportResultDto>> ImportPolicies(IFormFile file, CancellationToken ct)
    {
        ValidateFile(file);
        await using var stream = file.OpenReadStream();
        return Ok(await excelService.ImportPoliciesAsync(stream, ct));
    }

    [HttpGet("policies/export")]
    public async Task<IActionResult> ExportPolicies(CancellationToken ct) =>
        File(await excelService.ExportPoliciesAsync(ct), ExcelContentType, "policies-export.xlsx");

    [HttpPost("claims/import")]
    [ProducesResponseType(typeof(ExcelImportResultDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<ExcelImportResultDto>> ImportClaims(IFormFile file, CancellationToken ct)
    {
        ValidateFile(file);
        await using var stream = file.OpenReadStream();
        return Ok(await excelService.ImportClaimsAsync(stream, ct));
    }

    [HttpGet("claims/export")]
    public async Task<IActionResult> ExportClaims(CancellationToken ct) =>
        File(await excelService.ExportClaimsAsync(ct), ExcelContentType, "claims-export.xlsx");

    [HttpPost("customers/import")]
    [ProducesResponseType(typeof(ExcelImportResultDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<ExcelImportResultDto>> ImportCustomers(IFormFile file, CancellationToken ct)
    {
        ValidateFile(file);
        await using var stream = file.OpenReadStream();
        return Ok(await excelService.ImportCustomersAsync(stream, ct));
    }

    [HttpGet("customers/export")]
    public async Task<IActionResult> ExportCustomers(CancellationToken ct) =>
        File(await excelService.ExportCustomersAsync(ct), ExcelContentType, "customers-export.xlsx");

    private static void ValidateFile(IFormFile? file)
    {
        if (file is null || file.Length == 0)
            throw new ValidationException("Please upload a non-empty .xlsx Excel workbook.");
    }
}
