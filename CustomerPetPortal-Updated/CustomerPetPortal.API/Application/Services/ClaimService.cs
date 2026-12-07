using CustomerPetPortal.API.Application.DTOs;
using CustomerPetPortal.API.Application.Exceptions;
using CustomerPetPortal.API.Application.Helpers;
using CustomerPetPortal.API.Data;
using CustomerPetPortal.API.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace CustomerPetPortal.API.Application.Services;

public interface IClaimService
{
    Task<ClaimEligibilityDto> CheckEligibilityAsync(string policyNumber, DateTime? treatmentDate = null, CancellationToken ct = default);
    Task<ClaimDto> SubmitClaimAsync(SubmitClaimDto dto, CancellationToken ct = default);
    Task<ClaimDto> SubmitCustomerClaimAsync(int customerId, SubmitClaimDto dto, CancellationToken ct = default);
    Task<PagedResult<ClaimDto>> SearchClaimsAsync(ClaimSearchQuery query, CancellationToken ct = default);
    Task<ClaimDto> GetClaimByNumberAsync(string claimNumber, CancellationToken ct = default);
    Task<ClaimDto> UpdateClaimAsync(string claimNumber, UpdateClaimDto dto, CancellationToken ct = default);
    Task<ClaimDto> MoveToReviewAsync(string claimNumber, CancellationToken ct = default);
    Task<ClaimDto> ApproveClaimAsync(string claimNumber, ApproveClaimDto dto, CancellationToken ct = default);
    Task<ClaimDto> RejectClaimAsync(string claimNumber, RejectClaimDto dto, CancellationToken ct = default);
    Task<ClaimDto> RequestMoreInfoAsync(string claimNumber, RequestMoreInfoDto dto, CancellationToken ct = default);
    Task<ClaimDashboardDto> GetDashboardAsync(CancellationToken ct = default);
    Task<IReadOnlyList<MonthlyClaimReportDto>> GetMonthlyReportAsync(CancellationToken ct = default);
}

public class ClaimService(
    AppDbContext db,
    IPolicyService policyService,
    IClaimCalculatorService claimCalculator,
    ILogger<ClaimService> logger) : IClaimService
{
    public async Task<ClaimEligibilityDto> CheckEligibilityAsync(string policyNumber, DateTime? treatmentDate = null, CancellationToken ct = default)
    {
        var policy = await LoadPolicyWithCoveragesAndClaimsAsync(policyNumber, ct);
        var utcNow = DateTime.UtcNow;
        var derivedStatus = policyService.DeriveStatus(policy, utcNow);
        var (annualLimit, deductible, reimbursementPct) = ResolveCoverageTerms(policy);

        var usedAnnualLimit = policy.Claims
            .Where(c => c.Status is ClaimStatuses.Approved or ClaimStatuses.PartiallyApproved)
            .Sum(c => c.ApprovedAmount);
        var remaining = Math.Max(0m, annualLimit - usedAnnualLimit);

        var isEligible = derivedStatus is PolicyStatuses.Active or PolicyStatuses.ExpiringSoon;
        var message = isEligible ? "Policy is active and eligible for claims." : $"Policy is {derivedStatus} and not eligible.";

        if (isEligible && treatmentDate.HasValue)
        {
            var tDate = treatmentDate.Value.Date;
            if (tDate < policy.StartDate.Date || tDate > policy.EndDate.Date)
            {
                isEligible = false;
                message = $"Treatment date {tDate:yyyy-MM-dd} falls outside the policy term ({policy.StartDate:yyyy-MM-dd} to {policy.EndDate:yyyy-MM-dd}).";
            }
        }

        return new ClaimEligibilityDto
        {
            PolicyNumber = policy.PolicyNumber ?? $"POL-{policy.PolicyId}",
            IsEligible = isEligible,
            Message = message,
            StartDate = policy.StartDate,
            EndDate = policy.EndDate,
            AnnualLimit = annualLimit,
            Deductible = deductible,
            ReimbursementPct = reimbursementPct,
            UsedAnnualLimit = usedAnnualLimit,
            RemainingAnnualLimit = remaining
        };
    }

    public async Task<ClaimDto> SubmitCustomerClaimAsync(int customerId, SubmitClaimDto dto, CancellationToken ct = default)
    {
        var customer = await db.Customers.AsNoTracking().FirstOrDefaultAsync(c => c.CustomerId == customerId, ct)
            ?? throw new NotFoundException($"Customer {customerId} was not found.");

        var policy = await LoadPolicyWithCoveragesAndClaimsAsync(dto.PolicyNumber, ct);
        var belongsToCustomer = policy.CustomerId == customerId ||
            string.Equals(policy.CustomerEmail, customer.Email, StringComparison.OrdinalIgnoreCase);

        if (!belongsToCustomer)
            throw new BusinessRuleException($"Policy '{dto.PolicyNumber}' does not belong to customer {customerId}.");

        return await SubmitClaimAsync(dto, ct);
    }

    public async Task<ClaimDto> SubmitClaimAsync(SubmitClaimDto dto, CancellationToken ct = default)
    {
        if (dto.ClaimedAmount <= 0)
            throw new ValidationException("Claimed amount must be greater than zero.");

        var policy = await LoadPolicyWithCoveragesAndClaimsAsync(dto.PolicyNumber, ct);
        var derivedStatus = policyService.DeriveStatus(policy, DateTime.UtcNow);
        if (derivedStatus is not (PolicyStatuses.Active or PolicyStatuses.ExpiringSoon))
            throw new BusinessRuleException($"Claims can only be submitted for active policies. Policy '{policy.PolicyNumber}' is {derivedStatus}.");

        var treatmentDate = dto.TreatmentDate.Date;
        if (treatmentDate < policy.StartDate.Date || treatmentDate > policy.EndDate.Date)
            throw new ValidationException($"Treatment date must fall within the policy period ({policy.StartDate:yyyy-MM-dd} to {policy.EndDate:yyyy-MM-dd}).");

        var invoice = dto.InvoiceNumber.Trim();
        if (await db.Claims.AnyAsync(c => c.PolicyId == policy.PolicyId && c.InvoiceNumber.ToLower() == invoice.ToLower(), ct))
            throw new ConflictException($"Invoice number '{invoice}' has already been submitted for policy '{policy.PolicyNumber}'.");

        var claim = new Claim
        {
            ClaimNumber = DateTimeHelper.GenerateCode("CLM"),
            PolicyId = policy.PolicyId,
            TreatmentDate = treatmentDate,
            Clinic = dto.Clinic.Trim(),
            Diagnosis = dto.Diagnosis.Trim(),
            TreatmentDescription = dto.TreatmentDescription.Trim(),
            ClaimedAmount = Math.Round(dto.ClaimedAmount, 2),
            ApprovedAmount = 0m,
            InvoiceNumber = invoice,
            Status = ClaimStatuses.Submitted,
            CreatedDate = DateTime.UtcNow,
            Items = dto.Items.Select(i => new ClaimItem
            {
                Description = i.Description.Trim(),
                Amount = Math.Round(i.Amount, 2),
                Eligible = i.Eligible
            }).ToList(),
            Decisions =
            [
                new ClaimDecision
                {
                    Decision = ClaimStatuses.Submitted,
                    DecisionDate = DateTime.UtcNow,
                    Reason = "Claim submitted via Customer Portal.",
                    ApprovedAmount = 0m
                }
            ]
        };

        if (!string.IsNullOrWhiteSpace(dto.DocumentName))
        {
            claim.Documents.Add(new ClaimDocument
            {
                FileName = dto.DocumentName.Trim(),
                DocumentType = string.IsNullOrWhiteSpace(dto.DocumentType) ? "Invoice" : dto.DocumentType.Trim(),
                UploadedDate = DateTime.UtcNow
            });
        }

        db.Claims.Add(claim);
        await db.SaveChangesAsync(ct);

        logger.LogInformation("Submitted claim {ClaimNumber} for policy {PolicyNumber}.", claim.ClaimNumber, policy.PolicyNumber);
        return await GetClaimByNumberAsync(claim.ClaimNumber, ct);
    }

    public async Task<PagedResult<ClaimDto>> SearchClaimsAsync(ClaimSearchQuery query, CancellationToken ct = default)
    {
        var q = from c in db.Claims.AsNoTracking()
                join p in db.Policies.AsNoTracking() on c.PolicyId equals p.PolicyId
                select new { Claim = c, Policy = p };

        if (!string.IsNullOrWhiteSpace(query.Status))
            q = q.Where(x => x.Claim.Status.ToLower() == query.Status.Trim().ToLower());

        if (!string.IsNullOrWhiteSpace(query.PolicyNumber))
        {
            var term = query.PolicyNumber.Trim().ToLower();
            q = q.Where(x => x.Policy.PolicyNumber != null && x.Policy.PolicyNumber.ToLower().Contains(term));
        }

        if (!string.IsNullOrWhiteSpace(query.Clinic))
            q = q.Where(x => x.Claim.Clinic.ToLower().Contains(query.Clinic.Trim().ToLower()));

        if (query.TreatmentFrom.HasValue)
            q = q.Where(x => x.Claim.TreatmentDate >= query.TreatmentFrom.Value);

        if (query.TreatmentTo.HasValue)
            q = q.Where(x => x.Claim.TreatmentDate <= query.TreatmentTo.Value);

        if (query.MinAmount.HasValue)
            q = q.Where(x => x.Claim.ClaimedAmount >= query.MinAmount.Value);

        if (query.MaxAmount.HasValue)
            q = q.Where(x => x.Claim.ClaimedAmount <= query.MaxAmount.Value);

        var total = await q.CountAsync(ct);
        var page = Math.Max(1, query.Page);
        var pageSize = Math.Clamp(query.PageSize, 1, 100);

        var claimIds = await q
            .OrderByDescending(x => x.Claim.CreatedDate)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(x => x.Claim.ClaimId)
            .ToListAsync(ct);

        var claims = await db.Claims
            .AsNoTracking()
            .Where(c => claimIds.Contains(c.ClaimId))
            .Include(c => c.Policy).ThenInclude(p => p.Customer)
            .Include(c => c.Policy).ThenInclude(p => p.Pet)
            .Include(c => c.Policy).ThenInclude(p => p.Coverages)
            .Include(c => c.Policy).ThenInclude(p => p.Claims)
            .Include(c => c.Items)
            .Include(c => c.Decisions)
            .Include(c => c.Documents)
            .OrderByDescending(c => c.CreatedDate)
            .ToListAsync(ct);

        return new PagedResult<ClaimDto>
        {
            Items = claims.Select(MapClaim).ToList(),
            TotalCount = total,
            Page = page,
            PageSize = pageSize
        };
    }

    public async Task<ClaimDto> GetClaimByNumberAsync(string claimNumber, CancellationToken ct = default)
    {
        var claim = await db.Claims
            .AsNoTracking()
            .Include(c => c.Policy).ThenInclude(p => p.Customer)
            .Include(c => c.Policy).ThenInclude(p => p.Pet)
            .Include(c => c.Policy).ThenInclude(p => p.Coverages)
            .Include(c => c.Policy).ThenInclude(p => p.Claims)
            .Include(c => c.Items)
            .Include(c => c.Decisions)
            .Include(c => c.Documents)
            .FirstOrDefaultAsync(c => c.ClaimNumber.ToLower() == claimNumber.Trim().ToLower(), ct)
            ?? throw new NotFoundException($"Claim '{claimNumber}' was not found.");

        return MapClaim(claim);
    }

    public async Task<ClaimDto> UpdateClaimAsync(string claimNumber, UpdateClaimDto dto, CancellationToken ct = default)
    {
        var claim = await LoadMutableClaimAsync(claimNumber, ct);
        EnsureNotFinalized(claim);

        if (claim.Status is not (ClaimStatuses.Submitted or ClaimStatuses.MoreInfoRequired))
            throw new BusinessRuleException($"Claim '{claim.ClaimNumber}' in status '{claim.Status}' cannot be edited.");

        if (dto.ClaimedAmount <= 0)
            throw new ValidationException("Claimed amount must be greater than zero.");

        var treatmentDate = dto.TreatmentDate.Date;
        if (treatmentDate < claim.Policy.StartDate.Date || treatmentDate > claim.Policy.EndDate.Date)
            throw new ValidationException("Treatment date must fall within the policy period.");

        claim.TreatmentDate = treatmentDate;
        claim.Clinic = dto.Clinic.Trim();
        claim.Diagnosis = dto.Diagnosis.Trim();
        claim.TreatmentDescription = dto.TreatmentDescription.Trim();
        claim.ClaimedAmount = Math.Round(dto.ClaimedAmount, 2);

        await db.SaveChangesAsync(ct);
        return await GetClaimByNumberAsync(claim.ClaimNumber, ct);
    }

    public async Task<ClaimDto> MoveToReviewAsync(string claimNumber, CancellationToken ct = default)
    {
        var claim = await LoadMutableClaimAsync(claimNumber, ct);
        EnsureNotFinalized(claim);

        if (claim.Status is not (ClaimStatuses.Submitted or ClaimStatuses.MoreInfoRequired))
            throw new BusinessRuleException($"Cannot move claim from '{claim.Status}' to '{ClaimStatuses.UnderReview}'.");

        claim.Status = ClaimStatuses.UnderReview;
        claim.Decisions.Add(new ClaimDecision
        {
            Decision = ClaimStatuses.UnderReview,
            DecisionDate = DateTime.UtcNow,
            Reason = "Claim moved to review.",
            ApprovedAmount = 0m
        });

        await db.SaveChangesAsync(ct);
        return await GetClaimByNumberAsync(claim.ClaimNumber, ct);
    }

    public async Task<ClaimDto> ApproveClaimAsync(string claimNumber, ApproveClaimDto dto, CancellationToken ct = default)
    {
        var claim = await LoadMutableClaimAsync(claimNumber, ct);
        EnsureNotFinalized(claim);

        if (claim.Status != ClaimStatuses.UnderReview)
            throw new BusinessRuleException($"Claim must be '{ClaimStatuses.UnderReview}' before approval. Current status: '{claim.Status}'.");

        var (annualLimit, deductible, reimbursementPct) = ResolveCoverageTerms(claim.Policy);
        var remainingLimit = CalculateRemainingAnnualLimit(claim.Policy, claim.ClaimId, annualLimit);

        var calc = claimCalculator.Calculate(claim.ClaimedAmount, deductible, reimbursementPct, remainingLimit);
        var approvedAmount = dto.OverrideApprovedAmount.HasValue
            ? Math.Round(dto.OverrideApprovedAmount.Value, 2)
            : calc.FinalApprovedAmount;

        if (approvedAmount < 0 || approvedAmount > claim.ClaimedAmount)
            throw new ValidationException("Approved amount cannot be negative or exceed the claimed amount.");

        if (approvedAmount > remainingLimit)
            throw new BusinessRuleException($"Approved amount (${approvedAmount:F2}) exceeds the remaining annual limit (${remainingLimit:F2}).");

        var isPartial = dto.PartialApproval || approvedAmount < calc.FinalApprovedAmount;
        var finalStatus = isPartial ? ClaimStatuses.PartiallyApproved : ClaimStatuses.Approved;

        claim.ApprovedAmount = approvedAmount;
        claim.Status = finalStatus;
        claim.Decisions.Add(new ClaimDecision
        {
            Decision = finalStatus,
            DecisionDate = DateTime.UtcNow,
            Reason = string.IsNullOrWhiteSpace(dto.Reason) ? $"{finalStatus} after deductible and reimbursement calculation." : dto.Reason.Trim(),
            ApprovedAmount = approvedAmount
        });

        await db.SaveChangesAsync(ct);
        logger.LogInformation("Claim {ClaimNumber} finalized as {Status} for {ApprovedAmount}.", claim.ClaimNumber, finalStatus, approvedAmount);
        return await GetClaimByNumberAsync(claim.ClaimNumber, ct);
    }

    public async Task<ClaimDto> RejectClaimAsync(string claimNumber, RejectClaimDto dto, CancellationToken ct = default)
    {
        var claim = await LoadMutableClaimAsync(claimNumber, ct);
        EnsureNotFinalized(claim);

        if (claim.Status != ClaimStatuses.UnderReview)
            throw new BusinessRuleException($"Claim must be '{ClaimStatuses.UnderReview}' before rejection. Current status: '{claim.Status}'.");

        if (string.IsNullOrWhiteSpace(dto.Reason))
            throw new ValidationException("Rejection reason is required.");

        claim.ApprovedAmount = 0m;
        claim.Status = ClaimStatuses.Rejected;
        claim.Decisions.Add(new ClaimDecision
        {
            Decision = ClaimStatuses.Rejected,
            DecisionDate = DateTime.UtcNow,
            Reason = dto.Reason.Trim(),
            ApprovedAmount = 0m
        });

        await db.SaveChangesAsync(ct);
        logger.LogInformation("Rejected claim {ClaimNumber}.", claim.ClaimNumber);
        return await GetClaimByNumberAsync(claim.ClaimNumber, ct);
    }

    public async Task<ClaimDto> RequestMoreInfoAsync(string claimNumber, RequestMoreInfoDto dto, CancellationToken ct = default)
    {
        var claim = await LoadMutableClaimAsync(claimNumber, ct);
        EnsureNotFinalized(claim);

        if (claim.Status != ClaimStatuses.UnderReview)
            throw new BusinessRuleException($"Claim must be '{ClaimStatuses.UnderReview}' to request additional information.");

        if (string.IsNullOrWhiteSpace(dto.Reason))
            throw new ValidationException("Reason for requesting more information is required.");

        claim.Status = ClaimStatuses.MoreInfoRequired;
        claim.Decisions.Add(new ClaimDecision
        {
            Decision = ClaimStatuses.MoreInfoRequired,
            DecisionDate = DateTime.UtcNow,
            Reason = dto.Reason.Trim(),
            ApprovedAmount = 0m
        });

        await db.SaveChangesAsync(ct);
        return await GetClaimByNumberAsync(claim.ClaimNumber, ct);
    }

    public async Task<ClaimDashboardDto> GetDashboardAsync(CancellationToken ct = default)
    {
        var claims = await db.Claims
            .AsNoTracking()
            .Include(c => c.Policy).ThenInclude(p => p.Customer)
            .Include(c => c.Policy).ThenInclude(p => p.Pet)
            .Include(c => c.Policy).ThenInclude(p => p.Coverages)
            .Include(c => c.Policy).ThenInclude(p => p.Claims)
            .Include(c => c.Items)
            .Include(c => c.Decisions)
            .Include(c => c.Documents)
            .ToListAsync(ct);

        var byStatus = claims
            .GroupBy(c => c.Status)
            .Select(g => new ClaimStatusSummaryDto
            {
                Status = g.Key,
                Count = g.Count(),
                TotalClaimed = g.Sum(x => x.ClaimedAmount),
                TotalApproved = g.Sum(x => x.ApprovedAmount)
            })
            .ToList();

        var highestValue = claims
            .OrderByDescending(c => c.ClaimedAmount)
            .Take(5)
            .Select(MapClaim)
            .ToList();

        return new ClaimDashboardDto
        {
            SubmittedCount = claims.Count(c => c.Status == ClaimStatuses.Submitted),
            UnderReviewCount = claims.Count(c => c.Status == ClaimStatuses.UnderReview),
            ApprovedCount = claims.Count(c => c.Status == ClaimStatuses.Approved),
            PartiallyApprovedCount = claims.Count(c => c.Status == ClaimStatuses.PartiallyApproved),
            RejectedCount = claims.Count(c => c.Status == ClaimStatuses.Rejected),
            MoreInfoRequiredCount = claims.Count(c => c.Status == ClaimStatuses.MoreInfoRequired),
            TotalClaimedAmount = claims.Sum(c => c.ClaimedAmount),
            TotalApprovedAmount = claims.Sum(c => c.ApprovedAmount),
            AverageClaimAmount = claims.Count > 0 ? Math.Round(claims.Average(c => c.ClaimedAmount), 2) : 0m,
            ClaimsByStatus = byStatus,
            HighestValueClaims = highestValue
        };
    }

    public async Task<IReadOnlyList<MonthlyClaimReportDto>> GetMonthlyReportAsync(CancellationToken ct = default)
    {
        return await db.Claims
            .AsNoTracking()
            .GroupBy(c => new { c.TreatmentDate.Year, c.TreatmentDate.Month })
            .Select(g => new MonthlyClaimReportDto
            {
                Year = g.Key.Year,
                Month = g.Key.Month,
                ClaimCount = g.Count(),
                TotalClaimed = g.Sum(x => x.ClaimedAmount),
                TotalApproved = g.Sum(x => x.ApprovedAmount)
            })
            .OrderByDescending(r => r.Year)
            .ThenByDescending(r => r.Month)
            .ToListAsync(ct);
    }

    private async Task<Policy> LoadPolicyWithCoveragesAndClaimsAsync(string policyNumber, CancellationToken ct) =>
        await db.Policies
            .AsNoTracking()
            .Include(p => p.Coverages)
            .Include(p => p.Claims)
            .FirstOrDefaultAsync(p => p.PolicyNumber != null && p.PolicyNumber.ToLower() == policyNumber.Trim().ToLower(), ct)
            ?? throw new NotFoundException($"Policy '{policyNumber}' was not found.");

    private async Task<Claim> LoadMutableClaimAsync(string claimNumber, CancellationToken ct) =>
        await db.Claims
            .Include(c => c.Policy).ThenInclude(p => p.Coverages)
            .Include(c => c.Policy).ThenInclude(p => p.Claims)
            .Include(c => c.Decisions)
            .FirstOrDefaultAsync(c => c.ClaimNumber.ToLower() == claimNumber.Trim().ToLower(), ct)
            ?? throw new NotFoundException($"Claim '{claimNumber}' was not found.");

    private static (decimal AnnualLimit, decimal Deductible, decimal ReimbursementPct) ResolveCoverageTerms(Policy policy)
    {
        var cov = policy.Coverages.FirstOrDefault();
        return (
            cov?.AnnualLimit ?? policy.AnnualLimit ?? 10000m,
            cov?.Deductible ?? policy.Deductible ?? 250m,
            cov?.ReimbursementPct ?? policy.ReimbursementPercentage ?? 80m
        );
    }

    private static void EnsureNotFinalized(Claim claim)
    {
        if (ClaimStatuses.FinalizedStatuses.Contains(claim.Status))
            throw new BusinessRuleException($"Claim '{claim.ClaimNumber}' is already finalized ({claim.Status}) and cannot be processed again.");
    }

    private static decimal CalculateRemainingAnnualLimit(Policy policy, int excludeClaimId, decimal annualLimit)
    {
        var used = policy.Claims
            .Where(c => c.ClaimId != excludeClaimId &&
                        c.Status is ClaimStatuses.Approved or ClaimStatuses.PartiallyApproved)
            .Sum(c => c.ApprovedAmount);
        return Math.Max(0m, annualLimit - used);
    }

    private ClaimDto MapClaim(Claim c)
    {
        var (annualLimit, deductible, reimbursementPct) = ResolveCoverageTerms(c.Policy);
        var remaining = CalculateRemainingAnnualLimit(c.Policy, c.ClaimId, annualLimit);
        var calc = claimCalculator.Calculate(c.ClaimedAmount, deductible, reimbursementPct, remaining);

        return new ClaimDto
        {
            ClaimId = c.ClaimId,
            ClaimNumber = c.ClaimNumber,
            PolicyId = c.PolicyId,
            PolicyNumber = c.Policy.PolicyNumber ?? $"POL-{c.PolicyId}",
            CustomerId = c.Policy.CustomerId ?? 0,
            CustomerName = c.Policy.Customer is not null
                ? $"{c.Policy.Customer.FirstName} {c.Policy.Customer.LastName}".Trim()
                : c.Policy.CustomerName,
            PetId = c.Policy.PetId ?? 0,
            PetName = c.Policy.Pet?.PetName ?? c.Policy.PetName,
            TreatmentDate = c.TreatmentDate,
            Clinic = c.Clinic,
            Diagnosis = c.Diagnosis,
            TreatmentDescription = c.TreatmentDescription,
            ClaimedAmount = c.ClaimedAmount,
            CalculatedEligibleAmount = calc.FinalApprovedAmount,
            ApprovedAmount = c.ApprovedAmount,
            InvoiceNumber = c.InvoiceNumber,
            Status = c.Status,
            CreatedDate = c.CreatedDate,
            Items = c.Items.Select(i => new ClaimItemDto
            {
                ClaimItemId = i.ClaimItemId,
                Description = i.Description,
                Amount = i.Amount,
                Eligible = i.Eligible
            }).ToList(),
            Decisions = c.Decisions.OrderByDescending(d => d.DecisionDate).Select(d => new ClaimDecisionDto
            {
                DecisionId = d.DecisionId,
                Decision = d.Decision,
                DecisionDate = d.DecisionDate,
                Reason = d.Reason,
                ApprovedAmount = d.ApprovedAmount
            }).ToList(),
            Documents = c.Documents.Select(doc => new ClaimDocumentDto
            {
                DocumentId = doc.DocumentId,
                FileName = doc.FileName,
                DocumentType = doc.DocumentType,
                UploadedDate = doc.UploadedDate
            }).ToList()
        };
    }
}
