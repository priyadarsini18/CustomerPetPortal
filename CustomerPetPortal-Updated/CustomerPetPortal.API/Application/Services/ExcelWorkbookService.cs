using ClosedXML.Excel;
using CustomerPetPortal.API.Application.DTOs;
using CustomerPetPortal.API.Application.Exceptions;
using CustomerPetPortal.API.Data;
using CustomerPetPortal.API.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace CustomerPetPortal.API.Application.Services;

public class ExcelImportResultDto
{
    public int ImportedCount { get; set; }
    public int SkippedCount { get; set; }
    public List<string> Errors { get; set; } = [];
    public List<string> Warnings { get; set; } = [];
}

public interface IExcelWorkbookService
{
    Task<ExcelImportResultDto> ImportQuotesAsync(Stream stream, CancellationToken ct = default);
    Task<byte[]> ExportQuotesAsync(CancellationToken ct = default);

    Task<ExcelImportResultDto> ImportPoliciesAsync(Stream stream, CancellationToken ct = default);
    Task<byte[]> ExportPoliciesAsync(CancellationToken ct = default);

    Task<ExcelImportResultDto> ImportClaimsAsync(Stream stream, CancellationToken ct = default);
    Task<byte[]> ExportClaimsAsync(CancellationToken ct = default);

    Task<ExcelImportResultDto> ImportCustomersAsync(Stream stream, CancellationToken ct = default);
    Task<byte[]> ExportCustomersAsync(CancellationToken ct = default);
}

public class ExcelWorkbookService(
    AppDbContext db,
    IQuoteService quoteService,
    IPolicyService policyService,
    IClaimService claimService) : IExcelWorkbookService
{
    public async Task<ExcelImportResultDto> ImportQuotesAsync(Stream stream, CancellationToken ct = default)
    {
        using var workbook = OpenWorkbook(stream);
        var ws = workbook.Worksheets.FirstOrDefault(w => w.Name.Equals("Quotes", StringComparison.OrdinalIgnoreCase))
            ?? workbook.Worksheet(1);

        var result = new ExcelImportResultDto();
        var rows = ws.RangeUsed()?.RowsUsed().Skip(1) ?? [];

        foreach (var row in rows)
        {
            var rowNum = row.RowNumber();
            try
            {
                var email = row.Cell(1).GetString().Trim();
                var firstName = row.Cell(2).GetString().Trim();
                var lastName = row.Cell(3).GetString().Trim();
                var petName = row.Cell(4).GetString().Trim();
                var species = row.Cell(5).GetString().Trim();
                var breed = row.Cell(6).GetString().Trim();
                var dob = row.Cell(7).GetDateTime();
                var coverageType = row.Cell(8).GetString().Trim();
                var annualLimit = row.Cell(9).GetValue<decimal>();
                var deductible = row.Cell(10).GetValue<decimal>();
                var reimbursement = row.Cell(11).GetValue<decimal>();
                var wellness = row.Cell(12).GetBoolean();

                var created = await quoteService.CreateQuoteAsync(new CreateQuoteDto
                {
                    CustomerEmail = email,
                    FirstName = firstName,
                    LastName = lastName,
                    PetName = petName,
                    Species = species,
                    Breed = breed,
                    DateOfBirth = dob,
                    Coverage = new QuoteCoverageDto
                    {
                        CoverageType = string.IsNullOrWhiteSpace(coverageType) ? "Comprehensive" : coverageType,
                        AnnualLimit = annualLimit > 0 ? annualLimit : 10000m,
                        Deductible = deductible >= 0 ? deductible : 250m,
                        ReimbursementPct = reimbursement >= 50 ? reimbursement : 80m,
                        Wellness = wellness
                    }
                }, ct);

                result.ImportedCount++;
                if (!string.IsNullOrWhiteSpace(created.ValidationWarning))
                    result.Warnings.Add($"Row {rowNum}: {created.ValidationWarning}");
            }
            catch (Exception ex)
            {
                result.SkippedCount++;
                result.Errors.Add($"Row {rowNum}: {ex.Message}");
            }
        }

        return result;
    }

    public async Task<byte[]> ExportQuotesAsync(CancellationToken ct = default)
    {
        var quotes = await db.Quotes
            .AsNoTracking()
            .Include(q => q.Customer)
            .Include(q => q.Pet)
            .Include(q => q.Coverage)
            .OrderByDescending(q => q.CreatedDate)
            .ToListAsync(ct);

        using var wb = new XLWorkbook();
        var ws = wb.Worksheets.Add("Quotes");
        WriteHeaders(ws, "QuoteNumber", "CustomerEmail", "CustomerName", "PetName", "Species", "CoverageType", "AnnualLimit", "Deductible", "ReimbursementPct", "Wellness", "FinalPremium", "Status", "CreatedDate", "ExpiryDate");

        var r = 2;
        foreach (var q in quotes)
        {
            ws.Cell(r, 1).Value = q.QuoteNumber;
            ws.Cell(r, 2).Value = q.Customer.Email;
            ws.Cell(r, 3).Value = $"{q.Customer.FirstName} {q.Customer.LastName}".Trim();
            ws.Cell(r, 4).Value = q.Pet.PetName;
            ws.Cell(r, 5).Value = q.Pet.Species;
            ws.Cell(r, 6).Value = q.CoverageType;
            ws.Cell(r, 7).Value = q.Coverage?.AnnualLimit ?? q.AnnualLimit;
            ws.Cell(r, 8).Value = q.Coverage?.Deductible ?? q.Deductible;
            ws.Cell(r, 9).Value = q.Coverage?.ReimbursementPct ?? q.ReimbursementPct;
            ws.Cell(r, 10).Value = q.Coverage?.Wellness ?? q.WellnessAmount > 0;
            ws.Cell(r, 11).Value = q.FinalPremium;
            ws.Cell(r, 12).Value = q.Status.ToString();
            ws.Cell(r, 13).Value = q.CreatedDate.ToString("yyyy-MM-dd");
            ws.Cell(r, 14).Value = q.ExpiryDate.ToString("yyyy-MM-dd");
            r++;
        }

        ws.Columns().AdjustToContents();
        return SaveWorkbook(wb);
    }

    public async Task<ExcelImportResultDto> ImportPoliciesAsync(Stream stream, CancellationToken ct = default)
    {
        using var workbook = OpenWorkbook(stream);
        var ws = workbook.Worksheets.FirstOrDefault(w => w.Name.Equals("Policies", StringComparison.OrdinalIgnoreCase))
            ?? workbook.Worksheet(1);

        var result = new ExcelImportResultDto();
        var rows = ws.RangeUsed()?.RowsUsed().Skip(1) ?? [];

        foreach (var row in rows)
        {
            var rowNum = row.RowNumber();
            try
            {
                var quoteNumber = row.Cell(1).GetString().Trim();
                var policyNumber = row.Cell(2).GetString().Trim();
                var startDate = row.Cell(3).GetDateTime();
                var endDate = row.Cell(4).IsEmpty() ? (DateTime?)null : row.Cell(4).GetDateTime();
                var frequency = row.Cell(5).GetString().Trim();

                await policyService.CreatePolicyAsync(new CreatePolicyDto
                {
                    QuoteNumber = quoteNumber,
                    PolicyNumber = string.IsNullOrWhiteSpace(policyNumber) ? null : policyNumber,
                    StartDate = startDate,
                    EndDate = endDate,
                    PaymentFrequency = string.IsNullOrWhiteSpace(frequency) ? "Annual" : frequency
                }, ct);

                result.ImportedCount++;
            }
            catch (Exception ex)
            {
                result.SkippedCount++;
                result.Errors.Add($"Row {rowNum}: {ex.Message}");
            }
        }

        return result;
    }

    public async Task<byte[]> ExportPoliciesAsync(CancellationToken ct = default)
    {
        var policies = await db.Policies
            .AsNoTracking()
            .Include(p => p.Customer)
            .Include(p => p.Pet)
            .Include(p => p.Quote)
            .Include(p => p.Coverages)
            .OrderByDescending(p => p.PolicyId)
            .ToListAsync(ct);

        using var wb = new XLWorkbook();
        var ws = wb.Worksheets.Add("Policies");
        WriteHeaders(ws, "PolicyNumber", "QuoteNumber", "CustomerEmail", "PetName", "StartDate", "EndDate", "PaymentFrequency", "Premium", "Status");

        var r = 2;
        var utcNow = DateTime.UtcNow;
        foreach (var p in policies)
        {
            ws.Cell(r, 1).Value = p.PolicyNumber ?? $"POL-{p.PolicyId}";
            ws.Cell(r, 2).Value = p.Quote?.QuoteNumber ?? p.QuoteNumber;
            ws.Cell(r, 3).Value = p.Customer?.Email ?? p.CustomerEmail;
            ws.Cell(r, 4).Value = p.Pet?.PetName ?? p.PetName;
            ws.Cell(r, 5).Value = p.StartDate.ToString("yyyy-MM-dd");
            ws.Cell(r, 6).Value = p.EndDate.ToString("yyyy-MM-dd");
            ws.Cell(r, 7).Value = p.PaymentFrequency;
            ws.Cell(r, 8).Value = p.Premium;
            ws.Cell(r, 9).Value = policyService.DeriveStatus(p, utcNow);
            r++;
        }

        ws.Columns().AdjustToContents();
        return SaveWorkbook(wb);
    }

    public async Task<ExcelImportResultDto> ImportClaimsAsync(Stream stream, CancellationToken ct = default)
    {
        using var workbook = OpenWorkbook(stream);
        var ws = workbook.Worksheets.FirstOrDefault(w => w.Name.Equals("Claims", StringComparison.OrdinalIgnoreCase))
            ?? workbook.Worksheet(1);

        var result = new ExcelImportResultDto();
        var rows = ws.RangeUsed()?.RowsUsed().Skip(1) ?? [];

        foreach (var row in rows)
        {
            var rowNum = row.RowNumber();
            try
            {
                await claimService.SubmitClaimAsync(new SubmitClaimDto
                {
                    PolicyNumber = row.Cell(1).GetString().Trim(),
                    TreatmentDate = row.Cell(2).GetDateTime(),
                    Clinic = row.Cell(3).GetString().Trim(),
                    Diagnosis = row.Cell(4).GetString().Trim(),
                    TreatmentDescription = row.Cell(5).GetString().Trim(),
                    ClaimedAmount = row.Cell(6).GetValue<decimal>(),
                    InvoiceNumber = row.Cell(7).GetString().Trim(),
                    DocumentName = row.Cell(8).GetString().Trim()
                }, ct);

                result.ImportedCount++;
            }
            catch (Exception ex)
            {
                result.SkippedCount++;
                result.Errors.Add($"Row {rowNum}: {ex.Message}");
            }
        }

        return result;
    }

    public async Task<byte[]> ExportClaimsAsync(CancellationToken ct = default)
    {
        var claims = await db.Claims
            .AsNoTracking()
            .Include(c => c.Policy).ThenInclude(p => p.Pet)
            .OrderByDescending(c => c.CreatedDate)
            .ToListAsync(ct);

        using var wb = new XLWorkbook();
        var ws = wb.Worksheets.Add("Claims");
        WriteHeaders(ws, "ClaimNumber", "PolicyNumber", "PetName", "TreatmentDate", "Clinic", "Diagnosis", "ClaimedAmount", "ApprovedAmount", "InvoiceNumber", "Status");

        var r = 2;
        foreach (var c in claims)
        {
            ws.Cell(r, 1).Value = c.ClaimNumber;
            ws.Cell(r, 2).Value = c.Policy.PolicyNumber ?? $"POL-{c.PolicyId}";
            ws.Cell(r, 3).Value = c.Policy.Pet?.PetName ?? c.Policy.PetName;
            ws.Cell(r, 4).Value = c.TreatmentDate.ToString("yyyy-MM-dd");
            ws.Cell(r, 5).Value = c.Clinic;
            ws.Cell(r, 6).Value = c.Diagnosis;
            ws.Cell(r, 7).Value = c.ClaimedAmount;
            ws.Cell(r, 8).Value = c.ApprovedAmount;
            ws.Cell(r, 9).Value = c.InvoiceNumber;
            ws.Cell(r, 10).Value = c.Status;
            r++;
        }

        ws.Columns().AdjustToContents();
        return SaveWorkbook(wb);
    }

    public async Task<ExcelImportResultDto> ImportCustomersAsync(Stream stream, CancellationToken ct = default)
    {
        using var workbook = OpenWorkbook(stream);
        var ws = workbook.Worksheets.FirstOrDefault(w => w.Name.Equals("Customers", StringComparison.OrdinalIgnoreCase))
            ?? workbook.Worksheet(1);

        var result = new ExcelImportResultDto();
        var rows = ws.RangeUsed()?.RowsUsed().Skip(1) ?? [];

        foreach (var row in rows)
        {
            var rowNum = row.RowNumber();
            try
            {
                var email = row.Cell(3).GetString().Trim().ToLowerInvariant();
                if (string.IsNullOrWhiteSpace(email))
                    throw new ValidationException("Email is required.");

                if (await db.Customers.AnyAsync(c => c.Email.ToLower() == email, ct))
                    throw new ConflictException($"Customer '{email}' already exists.");

                var customer = new Customer
                {
                    FirstName = row.Cell(1).GetString().Trim(),
                    LastName = row.Cell(2).GetString().Trim(),
                    Email = email,
                    Phone = row.Cell(4).GetString().Trim(),
                    ZipCode = row.Cell(5).GetString().Trim(),
                    CommunicationPreference = string.IsNullOrWhiteSpace(row.Cell(6).GetString()) ? "Email" : row.Cell(6).GetString().Trim(),
                    AddressLine1 = row.Cell(7).GetString().Trim(),
                    City = row.Cell(8).GetString().Trim(),
                    State = row.Cell(9).GetString().Trim(),
                    IsActive = true
                };

                db.Customers.Add(customer);
                await db.SaveChangesAsync(ct);
                result.ImportedCount++;
            }
            catch (Exception ex)
            {
                result.SkippedCount++;
                result.Errors.Add($"Row {rowNum}: {ex.Message}");
            }
        }

        return result;
    }

    public async Task<byte[]> ExportCustomersAsync(CancellationToken ct = default)
    {
        var customers = await db.Customers
            .AsNoTracking()
            .Include(c => c.Pets)
            .OrderBy(c => c.CustomerId)
            .ToListAsync(ct);

        using var wb = new XLWorkbook();
        var ws = wb.Worksheets.Add("Customers");
        WriteHeaders(ws, "CustomerId", "FirstName", "LastName", "Email", "Phone", "ZipCode", "CommunicationPreference", "IsActive", "PrimaryAddress", "PetCount");

        var r = 2;
        foreach (var c in customers)
        {
            ws.Cell(r, 1).Value = c.CustomerId;
            ws.Cell(r, 2).Value = c.FirstName;
            ws.Cell(r, 3).Value = c.LastName;
            ws.Cell(r, 4).Value = c.Email;
            ws.Cell(r, 5).Value = c.Phone;
            ws.Cell(r, 6).Value = c.ZipCode;
            ws.Cell(r, 7).Value = c.CommunicationPreference;
            ws.Cell(r, 8).Value = c.IsActive;
            ws.Cell(r, 9).Value = string.IsNullOrWhiteSpace(c.AddressLine1)
                ? string.Empty
                : $"{c.AddressLine1}, {c.City}, {c.State} {c.ZipCode}";
            ws.Cell(r, 10).Value = c.Pets.Count(p => p.IsActive);
            r++;
        }

        ws.Columns().AdjustToContents();
        return SaveWorkbook(wb);
    }

    private static XLWorkbook OpenWorkbook(Stream stream)
    {
        try
        {
            return new XLWorkbook(stream);
        }
        catch (Exception ex)
        {
            throw new ValidationException($"Invalid Excel workbook: {ex.Message}");
        }
    }

    private static void WriteHeaders(IXLWorksheet ws, params string[] headers)
    {
        for (var i = 0; i < headers.Length; i++)
        {
            var cell = ws.Cell(1, i + 1);
            cell.Value = headers[i];
            cell.Style.Font.Bold = true;
        }
    }

    private static byte[] SaveWorkbook(XLWorkbook wb)
    {
        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        return ms.ToArray();
    }
}
