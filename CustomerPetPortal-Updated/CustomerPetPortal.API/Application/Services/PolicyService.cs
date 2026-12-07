using CustomerPetPortal.API.Application.DTOs;
using CustomerPetPortal.API.Application.Exceptions;
using CustomerPetPortal.API.Application.Helpers;
using CustomerPetPortal.API.Application.Options;
using CustomerPetPortal.API.Data;
using CustomerPetPortal.API.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace CustomerPetPortal.API.Application.Services;

public interface IPolicyService
{
    Task<PolicyDto> CreatePolicyAsync(CreatePolicyDto dto, CancellationToken ct = default);
    Task<PagedResult<PolicyDto>> SearchPoliciesAsync(PolicySearchQuery query, CancellationToken ct = default);
    Task<PolicyDto> GetPolicyByNumberAsync(string policyNumber, CancellationToken ct = default);
    Task<PolicyDto> UpdatePolicyAsync(string policyNumber, UpdatePolicyDto dto, CancellationToken ct = default);
    Task<PolicyDto> RenewPolicyAsync(string policyNumber, RenewPolicyDto dto, CancellationToken ct = default);
    Task<PolicyDto> CancelPolicyAsync(string policyNumber, CancelPolicyDto dto, CancellationToken ct = default);
    Task<IReadOnlyList<PolicyDto>> GetExpiringPoliciesAsync(CancellationToken ct = default);
    Task<PolicyDashboardDto> GetDashboardAsync(CancellationToken ct = default);
    string DeriveStatus(Policy policy, DateTime utcNow);
}

public class PolicyService(
    AppDbContext db,
    IOptions<PetInsuranceOptions> options,
    ILogger<PolicyService> logger) : IPolicyService
{
    private readonly PetInsuranceOptions _rules = options.Value;

    public string DeriveStatus(Policy policy, DateTime utcNow)
    {
        if (string.Equals(policy.Status, PolicyStatuses.Cancelled, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(policy.Status, PolicyStatuses.Inactive, StringComparison.OrdinalIgnoreCase))
            return PolicyStatuses.Cancelled;
        if (utcNow < policy.StartDate)
            return PolicyStatuses.Pending;
        if (utcNow > policy.EndDate)
            return PolicyStatuses.Expired;
        if ((policy.EndDate - utcNow).TotalDays <= _rules.RenewalWindowDays)
            return PolicyStatuses.ExpiringSoon;

        return PolicyStatuses.Active;
    }

    public async Task<PolicyDto> CreatePolicyAsync(CreatePolicyDto dto, CancellationToken ct = default)
    {
        var quote = await db.Quotes
            .Include(q => q.Customer)
            .Include(q => q.Pet)
            .Include(q => q.Coverage)
            .FirstOrDefaultAsync(q => q.QuoteNumber.ToLower() == dto.QuoteNumber.Trim().ToLower(), ct)
            ?? throw new NotFoundException($"Quote '{dto.QuoteNumber}' was not found.");

        if (quote.Status is QuoteStatus.Converted || await db.Policies.AnyAsync(p => p.QuoteId == quote.QuoteId, ct))
            throw new ConflictException($"Quote '{quote.QuoteNumber}' has already been converted into a policy.");

        if (quote.Status is QuoteStatus.Cancelled or QuoteStatus.Expired || quote.ExpiryDate <= DateTime.UtcNow)
            throw new BusinessRuleException($"Quote '{quote.QuoteNumber}' is expired or cancelled and cannot create a policy.");

        if (quote.Status is not (QuoteStatus.Active or QuoteStatus.Approved))
            throw new BusinessRuleException($"Only an active or approved quote can create a policy. Current status: {quote.Status}.");

        var policyNumber = string.IsNullOrWhiteSpace(dto.PolicyNumber)
            ? DateTimeHelper.GenerateCode("POL")
            : dto.PolicyNumber.Trim();

        if (await db.Policies.AnyAsync(p => p.PolicyNumber != null && p.PolicyNumber.ToLower() == policyNumber.ToLower(), ct))
            throw new ConflictException($"Policy number '{policyNumber}' already exists.");

        var startDate = dto.StartDate.Date;
        var endDate = dto.EndDate?.Date ?? startDate.AddYears(1);

        if (endDate <= startDate)
            throw new ValidationException("Policy end date must be later than the start date.");

        var covType = dto.CoverageOverride?.CoverageType.Trim() ?? (string.IsNullOrWhiteSpace(quote.CoverageType) ? "Comprehensive" : quote.CoverageType);
        var annualLimit = dto.CoverageOverride?.AnnualLimit ?? quote.Coverage?.AnnualLimit ?? (quote.AnnualLimit > 0 ? quote.AnnualLimit : 10000m);
        var deductible = dto.CoverageOverride?.Deductible ?? quote.Coverage?.Deductible ?? quote.Deductible;
        var reimbursement = dto.CoverageOverride?.ReimbursementPct ?? quote.Coverage?.ReimbursementPct ?? (quote.ReimbursementPct > 0 ? quote.ReimbursementPct : 80m);

        var petAge = Math.Max(0, DateTimeHelper.CalculateAgeInYears(quote.Pet.DateOfBirth));

        var policy = new Policy
        {
            PolicyNumber = policyNumber,
            QuoteId = quote.QuoteId,
            QuoteNumber = quote.QuoteNumber,
            CustomerId = quote.CustomerId,
            CustomerRef = $"CUST-{quote.CustomerId}",
            CustomerName = $"{quote.Customer.FirstName} {quote.Customer.LastName}".Trim(),
            CustomerEmail = quote.Customer.Email,
            CustomerPhone = quote.Customer.Phone,
            PetId = quote.PetId,
            PetRef = $"PET-{quote.PetId}",
            PetName = quote.Pet.PetName,
            PetType = quote.Pet.Species,
            Breed = quote.Pet.Breed,
            Age = petAge,
            StartDate = startDate,
            EndDate = endDate,
            PaymentFrequency = string.IsNullOrWhiteSpace(dto.PaymentFrequency) ? quote.PaymentFrequency : dto.PaymentFrequency.Trim(),
            Premium = dto.OverrideAnnualPremium ?? (quote.AnnualPremium > 0 ? quote.AnnualPremium : quote.FinalPremium * 12m),
            Coverage = covType,
            AnnualLimit = annualLimit,
            Deductible = deductible,
            ReimbursementPercentage = reimbursement,
            Coverages =
            [
                new PolicyCoverage
                {
                    CoverageType = covType,
                    AnnualLimit = annualLimit,
                    Deductible = deductible,
                    ReimbursementPct = reimbursement
                }
            ],
            Transactions =
            [
                new PolicyTransaction
                {
                    TransactionType = "Issue",
                    EffectiveDate = startDate,
                    Notes = $"Policy created from quote {quote.QuoteNumber}."
                }
            ]
        };
        policy.Status = DeriveStatus(policy, DateTime.UtcNow);

        quote.Status = QuoteStatus.Converted;
        db.Policies.Add(policy);
        await db.SaveChangesAsync(ct);

        logger.LogInformation("Created policy {PolicyNumber} from quote {QuoteNumber}.", policy.PolicyNumber, quote.QuoteNumber);
        return await GetPolicyByNumberAsync(policy.PolicyNumber!, ct);
    }

    public async Task<PagedResult<PolicyDto>> SearchPoliciesAsync(PolicySearchQuery query, CancellationToken ct = default)
    {
        var q = db.Policies
            .AsNoTracking()
            .Include(p => p.Customer)
            .Include(p => p.Pet)
            .Include(p => p.Quote)
            .Include(p => p.Coverages)
            .Include(p => p.Renewals)
            .Include(p => p.Transactions)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(query.PolicyNumber))
        {
            var term = query.PolicyNumber.Trim().ToLower();
            q = q.Where(p => p.PolicyNumber != null && p.PolicyNumber.ToLower().Contains(term));
        }

        if (!string.IsNullOrWhiteSpace(query.CustomerEmail))
        {
            var term = query.CustomerEmail.Trim().ToLower();
            q = q.Where(p => p.CustomerEmail.ToLower().Contains(term) || (p.Customer != null && p.Customer.Email.ToLower().Contains(term)));
        }

        if (!string.IsNullOrWhiteSpace(query.PetName))
        {
            var term = query.PetName.Trim().ToLower();
            q = q.Where(p => p.PetName.ToLower().Contains(term) || (p.Pet != null && p.Pet.PetName.ToLower().Contains(term)));
        }

        var all = await q.OrderByDescending(p => p.PolicyId).ToListAsync(ct);
        var utcNow = DateTime.UtcNow;

        var filtered = string.IsNullOrWhiteSpace(query.Status)
            ? all
            : all.Where(p => string.Equals(DeriveStatus(p, utcNow), query.Status.Trim(), StringComparison.OrdinalIgnoreCase)).ToList();

        var page = Math.Max(1, query.Page);
        var pageSize = Math.Clamp(query.PageSize, 1, 100);

        return new PagedResult<PolicyDto>
        {
            Items = filtered.Skip((page - 1) * pageSize).Take(pageSize).Select(p => MapPolicy(p, utcNow)).ToList(),
            TotalCount = filtered.Count,
            Page = page,
            PageSize = pageSize
        };
    }

    public async Task<PolicyDto> GetPolicyByNumberAsync(string policyNumber, CancellationToken ct = default)
    {
        var normalized = policyNumber.Trim().ToLower();
        var policy = await db.Policies
            .AsNoTracking()
            .Include(p => p.Customer)
            .Include(p => p.Pet)
            .Include(p => p.Quote)
            .Include(p => p.Coverages)
            .Include(p => p.Renewals)
            .Include(p => p.Transactions)
            .SingleOrDefaultAsync(p => p.PolicyNumber != null && p.PolicyNumber.ToLower() == normalized, ct)
            ?? throw new NotFoundException($"Policy '{policyNumber}' was not found.");

        return MapPolicy(policy, DateTime.UtcNow);
    }

    public async Task<PolicyDto> UpdatePolicyAsync(string policyNumber, UpdatePolicyDto dto, CancellationToken ct = default)
    {
        var policy = await LoadMutablePolicyAsync(policyNumber, ct);
        var effectiveStatus = DeriveStatus(policy, DateTime.UtcNow);

        if (effectiveStatus is PolicyStatuses.Cancelled or PolicyStatuses.Expired)
            throw new BusinessRuleException($"Cannot update a {effectiveStatus.ToLowerInvariant()} policy.");

        if (!string.IsNullOrWhiteSpace(dto.PaymentFrequency))
            policy.PaymentFrequency = dto.PaymentFrequency.Trim();

        if (dto.Coverage is not null)
        {
            policy.Coverage = dto.Coverage.CoverageType.Trim();
            policy.AnnualLimit = dto.Coverage.AnnualLimit;
            policy.Deductible = dto.Coverage.Deductible;
            policy.ReimbursementPercentage = dto.Coverage.ReimbursementPct;

            var cov = policy.Coverages.FirstOrDefault();
            if (cov is null)
            {
                policy.Coverages.Add(new PolicyCoverage
                {
                    CoverageType = dto.Coverage.CoverageType.Trim(),
                    AnnualLimit = dto.Coverage.AnnualLimit,
                    Deductible = dto.Coverage.Deductible,
                    ReimbursementPct = dto.Coverage.ReimbursementPct
                });
            }
            else
            {
                cov.CoverageType = dto.Coverage.CoverageType.Trim();
                cov.AnnualLimit = dto.Coverage.AnnualLimit;
                cov.Deductible = dto.Coverage.Deductible;
                cov.ReimbursementPct = dto.Coverage.ReimbursementPct;
            }

            policy.Transactions.Add(new PolicyTransaction
            {
                TransactionType = "CoverageChange",
                EffectiveDate = DateTime.UtcNow,
                Notes = dto.Notes ?? $"Updated coverage to {dto.Coverage.CoverageType}."
            });
        }

        await db.SaveChangesAsync(ct);
        return await GetPolicyByNumberAsync(policy.PolicyNumber!, ct);
    }

    public async Task<PolicyDto> RenewPolicyAsync(string policyNumber, RenewPolicyDto dto, CancellationToken ct = default)
    {
        var policy = await LoadMutablePolicyAsync(policyNumber, ct);
        var utcNow = DateTime.UtcNow;
        var currentStatus = DeriveStatus(policy, utcNow);

        if (currentStatus is PolicyStatuses.Cancelled or PolicyStatuses.Expired)
            throw new BusinessRuleException($"Cannot renew a {currentStatus.ToLowerInvariant()} policy.");

        var daysToExpiry = (policy.EndDate - utcNow).TotalDays;
        if (daysToExpiry > _rules.RenewalWindowDays)
            throw new BusinessRuleException($"Renewal is only allowed within {_rules.RenewalWindowDays} days of expiration.");

        var previousEndDate = policy.EndDate;
        var newStartDate = dto.NewStartDate?.Date ?? previousEndDate;
        var newEndDate = dto.NewEndDate?.Date ?? newStartDate.AddYears(1);

        if (newEndDate <= newStartDate)
            throw new ValidationException("Renewal end date must be later than start date.");

        var previousPremium = policy.Premium;
        var newPremium = dto.NewPremium ?? previousPremium;

        policy.Renewals.Add(new PolicyRenewal
        {
            PreviousEndDate = previousEndDate,
            NewStartDate = newStartDate,
            NewEndDate = newEndDate,
            PreviousPremium = previousPremium,
            NewPremium = newPremium,
            RenewalDate = utcNow
        });

        policy.Transactions.Add(new PolicyTransaction
        {
            TransactionType = "Renew",
            EffectiveDate = newStartDate,
            Notes = dto.Notes ?? $"Renewed through {newEndDate:yyyy-MM-dd}."
        });

        policy.StartDate = newStartDate;
        policy.EndDate = newEndDate;
        policy.Premium = newPremium;
        policy.Status = DeriveStatus(policy, utcNow);

        await db.SaveChangesAsync(ct);
        logger.LogInformation("Renewed policy {PolicyNumber} through {NewEndDate}.", policy.PolicyNumber, newEndDate);
        return await GetPolicyByNumberAsync(policy.PolicyNumber!, ct);
    }

    public async Task<PolicyDto> CancelPolicyAsync(string policyNumber, CancelPolicyDto dto, CancellationToken ct = default)
    {
        var policy = await LoadMutablePolicyAsync(policyNumber, ct);
        if (string.Equals(policy.Status, PolicyStatuses.Cancelled, StringComparison.OrdinalIgnoreCase))
            throw new BusinessRuleException($"Policy '{policy.PolicyNumber}' is already cancelled.");

        if (string.IsNullOrWhiteSpace(dto.Reason))
            throw new ValidationException("Cancellation reason is required.");

        var effectiveDate = dto.EffectiveDate.Date;
        if (effectiveDate < policy.StartDate.Date)
            throw new ValidationException("Cancellation date cannot be before the policy start date.");

        policy.Status = PolicyStatuses.Cancelled;
        policy.Transactions.Add(new PolicyTransaction
        {
            TransactionType = "Cancel",
            EffectiveDate = effectiveDate,
            Notes = string.IsNullOrWhiteSpace(dto.Notes) ? dto.Reason.Trim() : $"{dto.Reason.Trim()} - {dto.Notes.Trim()}"
        });

        await db.SaveChangesAsync(ct);
        logger.LogInformation("Cancelled policy {PolicyNumber}.", policy.PolicyNumber);
        return await GetPolicyByNumberAsync(policy.PolicyNumber!, ct);
    }

    public async Task<IReadOnlyList<PolicyDto>> GetExpiringPoliciesAsync(CancellationToken ct = default)
    {
        var utcNow = DateTime.UtcNow;
        var windowEnd = utcNow.AddDays(_rules.RenewalWindowDays);

        var policies = await db.Policies
            .AsNoTracking()
            .Include(p => p.Customer)
            .Include(p => p.Pet)
            .Include(p => p.Quote)
            .Include(p => p.Coverages)
            .Include(p => p.Renewals)
            .Include(p => p.Transactions)
            .Where(p => p.Status != PolicyStatuses.Cancelled &&
                        p.EndDate >= utcNow &&
                        p.EndDate <= windowEnd)
            .OrderBy(p => p.EndDate)
            .ToListAsync(ct);

        return policies.Select(p => MapPolicy(p, utcNow)).ToList();
    }

    public async Task<PolicyDashboardDto> GetDashboardAsync(CancellationToken ct = default)
    {
        var utcNow = DateTime.UtcNow;
        var policies = await db.Policies
            .AsNoTracking()
            .Include(p => p.Coverages)
            .ToListAsync(ct);

        var withDerived = policies.Select(p => new { Policy = p, EffectiveStatus = DeriveStatus(p, utcNow) }).ToList();

        var grouped = withDerived
            .GroupBy(x => x.EffectiveStatus)
            .Select(g => new PolicyStatusSummaryDto
            {
                Status = g.Key,
                Count = g.Count(),
                TotalPremium = g.Sum(x => x.Policy.Premium)
            })
            .ToList();

        return new PolicyDashboardDto
        {
            ActivePolicies = withDerived.Count(x => x.EffectiveStatus == PolicyStatuses.Active),
            ExpiringSoonPolicies = withDerived.Count(x => x.EffectiveStatus == PolicyStatuses.ExpiringSoon),
            ExpiredPolicies = withDerived.Count(x => x.EffectiveStatus == PolicyStatuses.Expired),
            CancelledPolicies = withDerived.Count(x => x.EffectiveStatus == PolicyStatuses.Cancelled),
            PendingPolicies = withDerived.Count(x => x.EffectiveStatus == PolicyStatuses.Pending),
            TotalWrittenPremium = withDerived
                .Where(x => x.EffectiveStatus != PolicyStatuses.Cancelled)
                .Sum(x => x.Policy.Premium),
            PoliciesByStatus = grouped
        };
    }

    private async Task<Policy> LoadMutablePolicyAsync(string policyNumber, CancellationToken ct) =>
        await db.Policies
            .Include(p => p.Customer)
            .Include(p => p.Pet)
            .Include(p => p.Quote)
            .Include(p => p.Coverages)
            .Include(p => p.Renewals)
            .Include(p => p.Transactions)
            .SingleOrDefaultAsync(p => p.PolicyNumber != null && p.PolicyNumber.ToLower() == policyNumber.Trim().ToLower(), ct)
            ?? throw new NotFoundException($"Policy '{policyNumber}' was not found.");

    private PolicyDto MapPolicy(Policy p, DateTime utcNow)
    {
        var coverages = p.Coverages.Count > 0
            ? p.Coverages.Select(c => new PolicyCoverageDto
            {
                PolicyCoverageId = c.PolicyCoverageId,
                CoverageType = c.CoverageType,
                AnnualLimit = c.AnnualLimit,
                Deductible = c.Deductible,
                ReimbursementPct = c.ReimbursementPct,
                Wellness = false
            }).ToList()
            :
            [
                new PolicyCoverageDto
                {
                    PolicyCoverageId = 0,
                    CoverageType = p.Coverage ?? "Comprehensive",
                    AnnualLimit = p.AnnualLimit ?? 10000m,
                    Deductible = p.Deductible ?? 250m,
                    ReimbursementPct = p.ReimbursementPercentage ?? 80m,
                    Wellness = false
                }
            ];

        return new PolicyDto
        {
            PolicyId = p.PolicyId,
            PolicyNumber = p.PolicyNumber ?? $"POL-{p.PolicyId}",
            QuoteId = p.QuoteId,
            QuoteNumber = p.Quote?.QuoteNumber ?? p.QuoteNumber,
            CustomerId = p.CustomerId ?? 0,
            CustomerName = p.Customer is not null ? $"{p.Customer.FirstName} {p.Customer.LastName}".Trim() : p.CustomerName,
            CustomerEmail = p.Customer?.Email ?? p.CustomerEmail,
            CustomerPhone = p.Customer?.Phone ?? p.CustomerPhone,
            PetId = p.PetId ?? 0,
            PetName = p.Pet?.PetName ?? p.PetName,
            Species = p.Pet?.Species ?? p.PetType,
            Breed = p.Pet?.Breed ?? p.Breed,
            PetAge = p.Pet is not null ? Math.Max(0, DateTimeHelper.CalculateAgeInYears(p.Pet.DateOfBirth)) : p.Age,
            StartDate = p.StartDate,
            EndDate = p.EndDate,
            PaymentFrequency = p.PaymentFrequency,
            Premium = p.Premium,
            Status = DeriveStatus(p, utcNow),
            Coverages = coverages,
            Renewals = p.Renewals.OrderByDescending(r => r.RenewalDate).Select(r => new PolicyRenewalDto
            {
                RenewalId = r.RenewalId,
                PreviousEndDate = r.PreviousEndDate,
                NewStartDate = r.NewStartDate,
                NewEndDate = r.NewEndDate,
                PreviousPremium = r.PreviousPremium,
                NewPremium = r.NewPremium,
                RenewalDate = r.RenewalDate
            }).ToList(),
            Transactions = p.Transactions.OrderByDescending(t => t.TransactionId).Select(t => new PolicyTransactionDto
            {
                TransactionId = t.TransactionId,
                TransactionType = t.TransactionType,
                EffectiveDate = t.EffectiveDate,
                Notes = t.Notes,
                CreatedDate = t.EffectiveDate
            }).ToList()
        };
    }
}
