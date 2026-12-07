using CustomerPetPortal.API.Application.DTOs;
using CustomerPetPortal.API.Application.Exceptions;
using CustomerPetPortal.API.Application.Helpers;
using CustomerPetPortal.API.Application.Options;
using CustomerPetPortal.API.Data;
using CustomerPetPortal.API.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace CustomerPetPortal.API.Application.Services;

public interface IQuoteService
{
    Task<QuoteDto> CreateQuoteAsync(CreateQuoteDto dto, CancellationToken ct = default);
    Task<PagedResult<QuoteDto>> SearchQuotesAsync(QuoteSearchQuery query, CancellationToken ct = default);
    Task<QuoteDto> GetQuoteByIdAsync(int quoteId, CancellationToken ct = default);
    Task<QuoteDto> UpdateQuoteAsync(int quoteId, UpdateQuoteDto dto, CancellationToken ct = default);
    Task<QuoteDto> RecalculateQuoteAsync(int quoteId, CancellationToken ct = default);
    Task<QuoteDto> ApproveQuoteAsync(int quoteId, ApproveQuoteDto? dto = null, CancellationToken ct = default);
    Task<ConvertQuoteResponseDto> ConvertQuoteAsync(int quoteId, CancellationToken ct = default);
    Task CancelQuoteAsync(int quoteId, CancellationToken ct = default);
    Task<QuoteDashboardDto> GetDashboardAsync(CancellationToken ct = default);
}

public class QuoteService(
    AppDbContext db,
    IPremiumCalculatorService calculator,
    IOptions<PetInsuranceOptions> options,
    ILogger<QuoteService> logger) : IQuoteService
{
    private readonly PetInsuranceOptions _rules = options.Value;

    public async Task<QuoteDto> CreateQuoteAsync(CreateQuoteDto dto, CancellationToken ct = default)
    {
        var customer = await ResolveOrCreateCustomerAsync(dto, ct);
        var pet = await ResolveOrCreatePetAsync(dto, customer, ct);

        var petAge = Math.Max(0, DateTimeHelper.CalculateAgeInYears(pet.DateOfBirth));
        if (petAge > _rules.MaxPetAgeYears)
            throw new ValidationException($"Pet age must be at most {_rules.MaxPetAgeYears} years.");

        var utcNow = DateTime.UtcNow;

        var hasDuplicate = await db.Quotes.AnyAsync(q =>
            q.CustomerId == customer.CustomerId &&
            q.PetId == pet.PetId &&
            (q.Status == QuoteStatus.Active || q.Status == QuoteStatus.Approved) &&
            q.ExpiryDate > utcNow &&
            q.CoverageType.ToLower() == dto.Coverage.CoverageType.Trim().ToLower(), ct);

        var activePetCount = await db.Pets.CountAsync(p => p.CustomerId == customer.CustomerId && p.IsActive, ct);
        var pricing = calculator.Calculate(pet.Species, Math.Max(1, petAge), dto.Coverage, dto.PaymentFrequency, activePetCount);
        var coverageType = dto.Coverage.CoverageType.Trim();
        var customerName = $"{customer.FirstName} {customer.LastName}".Trim();

        var quote = new Quote
        {
            QuoteNumber = DateTimeHelper.GenerateCode("QT"),
            CustomerId = customer.CustomerId,
            PetId = pet.PetId,
            CreatedDate = utcNow,
            ExpiryDate = utcNow.AddDays(_rules.QuoteExpiryDays),
            Status = QuoteStatus.Active,
            PaymentFrequency = string.IsNullOrWhiteSpace(dto.PaymentFrequency) ? "Monthly" : dto.PaymentFrequency.Trim(),
            BasePremium = pricing.BasePremium,
            AgeAdjustment = pricing.AgeAdjustment,
            WellnessAmount = pricing.WellnessAmount,
            DiscountAmount = pricing.DiscountAmount,
            FinalPremium = pricing.FinalPremium,
            AnnualPremium = pricing.AnnualPremium,
            CustomerName = customerName,
            CustomerEmail = customer.Email,
            CustomerPhone = customer.Phone,
            PetName = pet.PetName,
            PetType = pet.Species,
            Breed = pet.Breed,
            Age = petAge,
            CoverageType = coverageType,
            AnnualLimit = dto.Coverage.AnnualLimit,
            Deductible = dto.Coverage.Deductible,
            ReimbursementPct = dto.Coverage.ReimbursementPct,
            Coverage = new QuoteCoverage
            {
                AnnualLimit = dto.Coverage.AnnualLimit,
                Deductible = dto.Coverage.Deductible,
                ReimbursementPct = dto.Coverage.ReimbursementPct,
                Wellness = dto.Coverage.Wellness
            }
        };

        db.Quotes.Add(quote);
        await db.SaveChangesAsync(ct);

        logger.LogInformation("Created quote {QuoteNumber} for customer {CustomerId} and pet {PetId}.",
            quote.QuoteNumber, customer.CustomerId, pet.PetId);

        var result = MapQuote(quote, customer, pet);
        if (hasDuplicate)
            result.ValidationWarning = "An active quote already exists for this customer, pet, and coverage plan.";

        return result;
    }

    public async Task<PagedResult<QuoteDto>> SearchQuotesAsync(QuoteSearchQuery query, CancellationToken ct = default)
    {
        var utcNow = DateTime.UtcNow;

        var q = db.Quotes
            .AsNoTracking()
            .Include(x => x.Customer)
            .Include(x => x.Pet)
            .Include(x => x.Coverage)
            .AsQueryable();

        if (query.CustomerId.HasValue)
            q = q.Where(x => x.CustomerId == query.CustomerId.Value);

        if (!string.IsNullOrWhiteSpace(query.Email))
        {
            var emailTerm = query.Email.Trim().ToLower();
            q = q.Where(x => x.Customer.Email.ToLower().Contains(emailTerm) || x.CustomerEmail.ToLower().Contains(emailTerm));
        }

        if (!string.IsNullOrWhiteSpace(query.PetName))
        {
            var petTerm = query.PetName.Trim().ToLower();
            q = q.Where(x => x.Pet.PetName.ToLower().Contains(petTerm) || x.PetName.ToLower().Contains(petTerm));
        }

        if (!string.IsNullOrWhiteSpace(query.Species))
        {
            var speciesTerm = query.Species.Trim().ToLower();
            q = q.Where(x => x.Pet.Species.ToLower() == speciesTerm || x.PetType.ToLower() == speciesTerm);
        }

        if (!string.IsNullOrWhiteSpace(query.Plan))
        {
            var planTerm = query.Plan.Trim().ToLower();
            q = q.Where(x => x.CoverageType.ToLower().Contains(planTerm));
        }

        if (query.Status.HasValue)
        {
            if (query.Status.Value == QuoteStatus.Expired)
                q = q.Where(x => x.Status == QuoteStatus.Expired || (x.Status == QuoteStatus.Active && x.ExpiryDate <= utcNow));
            else
                q = q.Where(x => x.Status == query.Status.Value);
        }

        if (query.MinPremium.HasValue)
            q = q.Where(x => x.FinalPremium >= query.MinPremium.Value);

        if (query.MaxPremium.HasValue)
            q = q.Where(x => x.FinalPremium <= query.MaxPremium.Value);

        if (query.CreatedFrom.HasValue)
            q = q.Where(x => x.CreatedDate >= query.CreatedFrom.Value);

        if (query.CreatedTo.HasValue)
            q = q.Where(x => x.CreatedDate <= query.CreatedTo.Value);

        var total = await q.CountAsync(ct);

        q = (query.SortBy.Trim().ToLowerInvariant(), query.SortDesc) switch
        {
            ("finalpremium", true) => q.OrderByDescending(x => x.FinalPremium),
            ("finalpremium", false) => q.OrderBy(x => x.FinalPremium),
            ("expirydate", true) => q.OrderByDescending(x => x.ExpiryDate),
            ("expirydate", false) => q.OrderBy(x => x.ExpiryDate),
            (_, false) => q.OrderBy(x => x.CreatedDate),
            _ => q.OrderByDescending(x => x.CreatedDate)
        };

        var page = Math.Max(1, query.Page);
        var pageSize = Math.Clamp(query.PageSize, 1, 100);

        var items = await q
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        return new PagedResult<QuoteDto>
        {
            Items = items.Select(x => MapQuote(x, x.Customer, x.Pet)).ToList(),
            TotalCount = total,
            Page = page,
            PageSize = pageSize
        };
    }

    public async Task<QuoteDto> GetQuoteByIdAsync(int quoteId, CancellationToken ct = default)
    {
        var quote = await db.Quotes
            .AsNoTracking()
            .Include(q => q.Customer)
            .Include(q => q.Pet)
            .Include(q => q.Coverage)
            .FirstOrDefaultAsync(q => q.QuoteId == quoteId, ct)
            ?? throw new NotFoundException($"Quote {quoteId} was not found.");

        return MapQuote(quote, quote.Customer, quote.Pet);
    }

    public async Task<QuoteDto> UpdateQuoteAsync(int quoteId, UpdateQuoteDto dto, CancellationToken ct = default)
    {
        var quote = await LoadMutableQuoteAsync(quoteId, ct);
        EnsureQuoteEditable(quote);

        quote.PaymentFrequency = string.IsNullOrWhiteSpace(dto.PaymentFrequency) ? quote.PaymentFrequency : dto.PaymentFrequency.Trim();
        quote.CoverageType = dto.Coverage.CoverageType.Trim();
        quote.AnnualLimit = dto.Coverage.AnnualLimit;
        quote.Deductible = dto.Coverage.Deductible;
        quote.ReimbursementPct = dto.Coverage.ReimbursementPct;

        quote.Coverage ??= new QuoteCoverage { QuoteId = quote.QuoteId };
        quote.Coverage.AnnualLimit = dto.Coverage.AnnualLimit;
        quote.Coverage.Deductible = dto.Coverage.Deductible;
        quote.Coverage.ReimbursementPct = dto.Coverage.ReimbursementPct;
        quote.Coverage.Wellness = dto.Coverage.Wellness;

        await RecalculateInternalAsync(quote, ct);
        await db.SaveChangesAsync(ct);

        return MapQuote(quote, quote.Customer, quote.Pet);
    }

    public async Task<QuoteDto> RecalculateQuoteAsync(int quoteId, CancellationToken ct = default)
    {
        var quote = await LoadMutableQuoteAsync(quoteId, ct);
        EnsureQuoteEditable(quote);

        await RecalculateInternalAsync(quote, ct);
        await db.SaveChangesAsync(ct);

        return MapQuote(quote, quote.Customer, quote.Pet);
    }

    public async Task<QuoteDto> ApproveQuoteAsync(int quoteId, ApproveQuoteDto? dto = null, CancellationToken ct = default)
    {
        var quote = await LoadMutableQuoteAsync(quoteId, ct);

        if (quote.Status == QuoteStatus.Converted)
            throw new BusinessRuleException($"Quote {quote.QuoteNumber} has already been converted to a policy.");

        EnsureQuoteEditable(quote);

        quote.Status = QuoteStatus.Approved;
        await db.SaveChangesAsync(ct);

        logger.LogInformation("Approved quote {QuoteNumber}.", quote.QuoteNumber);

        if (dto?.ConvertToPolicy == true)
        {
            await ConvertQuoteAsync(quoteId, ct);
            return await GetQuoteByIdAsync(quoteId, ct);
        }

        return MapQuote(quote, quote.Customer, quote.Pet);
    }

    public async Task<ConvertQuoteResponseDto> ConvertQuoteAsync(int quoteId, CancellationToken ct = default)
    {
        var quote = await LoadMutableQuoteAsync(quoteId, ct);

        if (quote.Status == QuoteStatus.Converted || await db.Policies.AnyAsync(p => p.QuoteId == quote.QuoteId, ct))
            throw new BusinessRuleException($"Quote {quote.QuoteNumber} has already been converted and cannot be converted twice.");

        EnsureQuoteEditable(quote);

        var startDate = DateTime.UtcNow.Date;
        var endDate = startDate.AddYears(1);
        var coverageType = string.IsNullOrWhiteSpace(quote.CoverageType) ? "Comprehensive" : quote.CoverageType;
        var annualLimit = quote.Coverage?.AnnualLimit ?? (quote.AnnualLimit > 0 ? quote.AnnualLimit : 10000m);
        var deductible = quote.Coverage?.Deductible ?? quote.Deductible;
        var reimbursement = quote.Coverage?.ReimbursementPct ?? (quote.ReimbursementPct > 0 ? quote.ReimbursementPct : 80m);
        var petAge = Math.Max(0, DateTimeHelper.CalculateAgeInYears(quote.Pet.DateOfBirth));

        var policy = new Policy
        {
            PolicyNumber = DateTimeHelper.GenerateCode("POL"),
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
            PaymentFrequency = quote.PaymentFrequency,
            Premium = quote.AnnualPremium > 0 ? quote.AnnualPremium : quote.FinalPremium * 12m,
            Status = PolicyStatuses.Active,
            Coverage = coverageType,
            AnnualLimit = annualLimit,
            Deductible = deductible,
            ReimbursementPercentage = reimbursement,
            Coverages =
            [
                new PolicyCoverage
                {
                    CoverageType = coverageType,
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
                    Notes = $"Issued from quote {quote.QuoteNumber}."
                }
            ]
        };

        quote.Status = QuoteStatus.Converted;
        db.Policies.Add(policy);
        await db.SaveChangesAsync(ct);

        logger.LogInformation("Converted quote {QuoteNumber} into policy {PolicyNumber}.", quote.QuoteNumber, policy.PolicyNumber);

        return new ConvertQuoteResponseDto
        {
            QuoteId = quote.QuoteId,
            QuoteNumber = quote.QuoteNumber,
            QuoteStatus = quote.Status.ToString(),
            PolicyId = policy.PolicyId,
            PolicyNumber = policy.PolicyNumber ?? string.Empty
        };
    }

    public async Task CancelQuoteAsync(int quoteId, CancellationToken ct = default)
    {
        var quote = await LoadMutableQuoteAsync(quoteId, ct);

        if (quote.Status == QuoteStatus.Converted)
            throw new BusinessRuleException("A converted quote cannot be cancelled.");
        if (quote.Status == QuoteStatus.Cancelled)
            throw new BusinessRuleException("Quote is already cancelled.");

        quote.Status = QuoteStatus.Cancelled;
        await db.SaveChangesAsync(ct);
        logger.LogInformation("Cancelled quote {QuoteNumber}.", quote.QuoteNumber);
    }

    public async Task<QuoteDashboardDto> GetDashboardAsync(CancellationToken ct = default)
    {
        var utcNow = DateTime.UtcNow;
        var soonThreshold = utcNow.AddDays(7);

        var quotes = await db.Quotes
            .AsNoTracking()
            .Include(q => q.Customer)
            .Include(q => q.Pet)
            .Include(q => q.Coverage)
            .ToListAsync(ct);

        var byPlan = quotes
            .GroupBy(q => new
            {
                Plan = string.IsNullOrWhiteSpace(q.CoverageType) ? "Unspecified" : q.CoverageType,
                Status = ResolveEffectiveStatus(q, utcNow).ToString()
            })
            .Select(g => new QuotePlanSummaryDto
            {
                Plan = g.Key.Plan,
                Status = g.Key.Status,
                Count = g.Count()
            })
            .OrderByDescending(x => x.Count)
            .ToList();

        var expiringSoon = quotes
            .Where(q => (q.Status == QuoteStatus.Active || q.Status == QuoteStatus.Approved) &&
                        q.ExpiryDate > utcNow &&
                        q.ExpiryDate <= soonThreshold)
            .OrderBy(q => q.ExpiryDate)
            .Take(10)
            .Select(q => MapQuote(q, q.Customer, q.Pet))
            .ToList();

        return new QuoteDashboardDto
        {
            TotalQuotes = quotes.Count,
            ActiveQuotes = quotes.Count(q => ResolveEffectiveStatus(q, utcNow) is QuoteStatus.Active or QuoteStatus.Approved),
            ExpiredQuotes = quotes.Count(q => ResolveEffectiveStatus(q, utcNow) == QuoteStatus.Expired),
            ConvertedQuotes = quotes.Count(q => q.Status == QuoteStatus.Converted),
            AveragePremium = quotes.Count > 0 ? Math.Round(quotes.Average(q => q.FinalPremium), 2) : 0m,
            QuotesByPlan = byPlan,
            ExpiringSoonQuotes = expiringSoon
        };
    }

    private async Task<Quote> LoadMutableQuoteAsync(int quoteId, CancellationToken ct) =>
        await db.Quotes
            .Include(q => q.Customer)
            .Include(q => q.Pet)
            .Include(q => q.Coverage)
            .FirstOrDefaultAsync(q => q.QuoteId == quoteId, ct)
            ?? throw new NotFoundException($"Quote {quoteId} was not found.");

    private static void EnsureQuoteEditable(Quote quote)
    {
        var effective = ResolveEffectiveStatus(quote, DateTime.UtcNow);
        if (effective == QuoteStatus.Expired)
            throw new BusinessRuleException($"Quote {quote.QuoteNumber} is expired and cannot be modified or converted.");
        if (effective == QuoteStatus.Cancelled)
            throw new BusinessRuleException($"Quote {quote.QuoteNumber} is cancelled and cannot be modified or converted.");
        if (effective == QuoteStatus.Converted)
            throw new BusinessRuleException($"Quote {quote.QuoteNumber} has already been converted.");
    }

    private async Task RecalculateInternalAsync(Quote quote, CancellationToken ct)
    {
        var petAge = Math.Max(0, DateTimeHelper.CalculateAgeInYears(quote.Pet.DateOfBirth));
        if (petAge > _rules.MaxPetAgeYears)
            throw new ValidationException($"Pet age must be at most {_rules.MaxPetAgeYears} years.");

        var covDto = new QuoteCoverageDto
        {
            CoverageType = string.IsNullOrWhiteSpace(quote.CoverageType) ? "Comprehensive" : quote.CoverageType,
            AnnualLimit = quote.Coverage?.AnnualLimit ?? quote.AnnualLimit,
            Deductible = quote.Coverage?.Deductible ?? quote.Deductible,
            ReimbursementPct = quote.Coverage?.ReimbursementPct ?? quote.ReimbursementPct,
            Wellness = quote.Coverage?.Wellness ?? false
        };

        var activePets = await db.Pets.CountAsync(p => p.CustomerId == quote.CustomerId && p.IsActive, ct);
        var pricing = calculator.Calculate(quote.Pet.Species, Math.Max(1, petAge), covDto, quote.PaymentFrequency, activePets);

        quote.BasePremium = pricing.BasePremium;
        quote.AgeAdjustment = pricing.AgeAdjustment;
        quote.WellnessAmount = pricing.WellnessAmount;
        quote.DiscountAmount = pricing.DiscountAmount;
        quote.FinalPremium = pricing.FinalPremium;
        quote.AnnualPremium = pricing.AnnualPremium;
        quote.Age = petAge;
    }

    private async Task<Customer> ResolveOrCreateCustomerAsync(CreateQuoteDto dto, CancellationToken ct)
    {
        if (dto.CustomerId.HasValue)
        {
            return await db.Customers.FirstOrDefaultAsync(c => c.CustomerId == dto.CustomerId.Value, ct)
                ?? throw new NotFoundException($"Customer {dto.CustomerId.Value} was not found.");
        }

        if (string.IsNullOrWhiteSpace(dto.CustomerEmail))
            throw new ValidationException("Customer email is mandatory when CustomerId is not provided.");

        var normalizedEmail = dto.CustomerEmail.Trim().ToLowerInvariant();
        var existing = await db.Customers.FirstOrDefaultAsync(c => c.Email.ToLower() == normalizedEmail, ct);
        if (existing is not null) return existing;

        var customer = new Customer
        {
            FirstName = string.IsNullOrWhiteSpace(dto.FirstName) ? "Customer" : dto.FirstName.Trim(),
            LastName = dto.LastName?.Trim() ?? string.Empty,
            Email = normalizedEmail,
            Phone = dto.CustomerPhone?.Trim() ?? string.Empty,
            ZipCode = dto.ZipCode?.Trim() ?? string.Empty,
            IsActive = true
        };
        db.Customers.Add(customer);
        await db.SaveChangesAsync(ct);
        return customer;
    }

    private async Task<Pet> ResolveOrCreatePetAsync(CreateQuoteDto dto, Customer customer, CancellationToken ct)
    {
        if (dto.PetId.HasValue)
        {
            var pet = await db.Pets.FirstOrDefaultAsync(p => p.PetId == dto.PetId.Value && p.CustomerId == customer.CustomerId, ct)
                ?? throw new NotFoundException($"Pet {dto.PetId.Value} for customer {customer.CustomerId} was not found.");
            return pet;
        }

        if (string.IsNullOrWhiteSpace(dto.PetName))
            throw new ValidationException("Pet name is mandatory when PetId is not provided.");

        var petName = dto.PetName.Trim();
        var species = string.IsNullOrWhiteSpace(dto.Species) ? "Dog" : dto.Species.Trim();

        var existing = await db.Pets.FirstOrDefaultAsync(p =>
            p.CustomerId == customer.CustomerId &&
            p.IsActive &&
            p.PetName.ToLower() == petName.ToLower() &&
            p.Species.ToLower() == species.ToLower(), ct);

        if (existing is not null) return existing;

        DateTime dob;
        if (dto.DateOfBirth.HasValue)
            dob = dto.DateOfBirth.Value.Date;
        else if (dto.Age.HasValue && dto.Age.Value >= 0)
            dob = DateTime.UtcNow.Date.AddYears(-Math.Max(1, dto.Age.Value));
        else
            throw new ValidationException("Pet age or valid DateOfBirth is required.");

        var newPet = new Pet
        {
            CustomerId = customer.CustomerId,
            PetName = petName,
            Species = species,
            Breed = dto.Breed?.Trim() ?? string.Empty,
            DateOfBirth = dob,
            Gender = string.IsNullOrWhiteSpace(dto.Gender) ? "Unknown" : dto.Gender.Trim(),
            HasPreExistingCondition = dto.HasPreExistingCondition,
            IsActive = true
        };
        db.Pets.Add(newPet);
        await db.SaveChangesAsync(ct);
        return newPet;
    }

    private static QuoteStatus ResolveEffectiveStatus(Quote quote, DateTime utcNow)
    {
        if (quote.Status is QuoteStatus.Converted or QuoteStatus.Cancelled or QuoteStatus.Expired)
            return quote.Status;

        return quote.ExpiryDate <= utcNow ? QuoteStatus.Expired : quote.Status;
    }

    private static QuoteDto MapQuote(Quote quote, Customer? customer, Pet? pet) => new()
    {
        QuoteId = quote.QuoteId,
        QuoteNumber = quote.QuoteNumber,
        CustomerId = quote.CustomerId,
        CustomerName = !string.IsNullOrWhiteSpace(quote.CustomerName)
            ? quote.CustomerName
            : (customer is null ? string.Empty : $"{customer.FirstName} {customer.LastName}".Trim()),
        CustomerEmail = !string.IsNullOrWhiteSpace(quote.CustomerEmail) ? quote.CustomerEmail : (customer?.Email ?? string.Empty),
        CustomerPhone = !string.IsNullOrWhiteSpace(quote.CustomerPhone) ? quote.CustomerPhone : (customer?.Phone ?? string.Empty),
        PetId = quote.PetId,
        PetName = !string.IsNullOrWhiteSpace(quote.PetName) ? quote.PetName : (pet?.PetName ?? string.Empty),
        Species = !string.IsNullOrWhiteSpace(quote.PetType) ? quote.PetType : (pet?.Species ?? string.Empty),
        Breed = !string.IsNullOrWhiteSpace(quote.Breed) ? quote.Breed : (pet?.Breed ?? string.Empty),
        PetAge = quote.Age > 0 ? quote.Age : (pet is null ? 0 : Math.Max(0, DateTimeHelper.CalculateAgeInYears(pet.DateOfBirth))),
        CreatedDate = quote.CreatedDate,
        ExpiryDate = quote.ExpiryDate,
        Status = ResolveEffectiveStatus(quote, DateTime.UtcNow),
        PaymentFrequency = quote.PaymentFrequency,
        BasePremium = quote.BasePremium,
        AgeAdjustment = quote.AgeAdjustment,
        WellnessAmount = quote.WellnessAmount,
        DiscountAmount = quote.DiscountAmount,
        FinalPremium = quote.FinalPremium,
        AnnualPremium = quote.AnnualPremium,
        Coverage = new QuoteCoverageDto
        {
            QuoteCoverageId = quote.Coverage?.QuoteCoverageId ?? 0,
            CoverageType = string.IsNullOrWhiteSpace(quote.CoverageType) ? "Comprehensive" : quote.CoverageType,
            AnnualLimit = quote.Coverage?.AnnualLimit ?? quote.AnnualLimit,
            Deductible = quote.Coverage?.Deductible ?? quote.Deductible,
            ReimbursementPct = quote.Coverage?.ReimbursementPct ?? quote.ReimbursementPct,
            Wellness = quote.Coverage?.Wellness ?? quote.WellnessAmount > 0
        }
    };
}
