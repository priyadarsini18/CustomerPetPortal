using CustomerPetPortal.API.Application.DTOs;
using CustomerPetPortal.API.Application.Exceptions;
using CustomerPetPortal.API.Application.Helpers;
using CustomerPetPortal.API.Data;
using CustomerPetPortal.API.Domain.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace CustomerPetPortal.API.Application.Services;

public interface ICustomerPortalService
{
    Task<CustomerDto> RegisterCustomerAsync(RegisterCustomerDto dto, CancellationToken ct = default);
    Task<LoginResponseDto> LoginAsync(LoginRequestDto dto, CancellationToken ct = default);
    Task<IReadOnlyList<CustomerDto>> GetCustomersAsync(CancellationToken ct = default);
    Task<CustomerDto> GetCustomerByIdAsync(int customerId, CancellationToken ct = default);
    Task<CustomerDto> UpdateProfileAsync(int customerId, UpdateCustomerProfileDto dto, CancellationToken ct = default);
    Task DeleteCustomerAsync(int customerId, CancellationToken ct = default);
    Task<PetDto> AddPetAsync(int customerId, CreatePetDto dto, CancellationToken ct = default);
    Task<IReadOnlyList<PetDto>> GetPetsAsync(int customerId, CancellationToken ct = default);
    Task<PetDto> UpdatePetAsync(int customerId, int petId, UpdatePetDto dto, CancellationToken ct = default);
    Task<PetDto?> DeleteOrDeactivatePetAsync(int customerId, int petId, bool deactivateOnly, CancellationToken ct = default);
    Task<CustomerDashboardDto> GetDashboardAsync(int customerId, CancellationToken ct = default);
    Task<IReadOnlyList<CustomerPolicySummaryDto>> GetCustomerPoliciesAsync(int customerId, CancellationToken ct = default);
    Task<CustomerPolicySummaryDto> CreateCustomerPolicyAsync(int customerId, CreateCustomerPolicyDto dto, CancellationToken ct = default);
    Task<CustomerPolicySummaryDto> DeactivateCustomerPolicyAsync(int customerId, int policyId, CancellationToken ct = default);
    Task DeleteCustomerPolicyAsync(int customerId, int policyId, CancellationToken ct = default);
    Task<IReadOnlyList<QuoteDto>> GetCustomerQuotesAsync(int customerId, CancellationToken ct = default);
    Task<IReadOnlyList<CustomerClaimSummaryDto>> GetCustomerClaimsAsync(int customerId, CancellationToken ct = default);
}

public class CustomerPortalService(
    AppDbContext db,
    IPasswordHasher<AppUser> passwordHasher,
    IPolicyService policyService,
    ILogger<CustomerPortalService> logger) : ICustomerPortalService
{
    public async Task<CustomerDto> RegisterCustomerAsync(RegisterCustomerDto dto, CancellationToken ct = default)
    {
        var normalizedEmail = dto.Email.Trim().ToLowerInvariant();
        if (await db.Customers.AnyAsync(c => c.Email.ToLower() == normalizedEmail, ct))
            throw new ConflictException("Email already exists");

        if (await db.Users.AnyAsync(u => u.UserName.ToLower() == normalizedEmail, ct))
            throw new ConflictException("A user with this email already exists.");

        var resolvedAddress = dto.ResolveAddress();

        var strategy = db.Database.CreateExecutionStrategy();
        var customerId = await strategy.ExecuteAsync(async () =>
        {
            await using var transaction = await db.Database.BeginTransactionAsync(ct);

            var customer = new Customer
            {
                FirstName = dto.FirstName.Trim(),
                LastName = dto.LastName.Trim(),
                Email = normalizedEmail,
                Phone = dto.Phone.Trim(),
                AddressLine1 = resolvedAddress.Line1,
                City = resolvedAddress.City,
                State = resolvedAddress.State,
                ZipCode = resolvedAddress.ZipCode,
                CommunicationPreference = string.IsNullOrWhiteSpace(dto.CommunicationPreference)
                    ? "Email"
                    : dto.CommunicationPreference.Trim(),
                IsActive = true
            };

            db.Customers.Add(customer);
            await db.SaveChangesAsync(ct);

            var user = new AppUser
            {
                UserName = normalizedEmail,
                Role = "Customer"
            };
            user.PasswordHash = passwordHasher.HashPassword(user, dto.Password);
            db.Users.Add(user);

            await db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);

            logger.LogInformation(
                "Registered customer {CustomerId} and portal user {UserId}.",
                customer.CustomerId, user.AppUserId);

            return customer.CustomerId;
        });

        return await GetCustomerByIdAsync(customerId, ct);
    }

    public async Task<IReadOnlyList<CustomerDto>> GetCustomersAsync(CancellationToken ct = default)
    {
        var customers = await db.Customers
            .AsNoTracking()
            .OrderByDescending(c => c.CustomerId)
            .ToListAsync(ct);

        return customers.Select(MapCustomer).ToList();
    }

    public async Task<LoginResponseDto> LoginAsync(LoginRequestDto dto, CancellationToken ct = default)
    {
        var normalized = dto.ResolveUserName().ToLowerInvariant();
        var user = await db.Users.FirstOrDefaultAsync(u => u.UserName.ToLower() == normalized, ct)
            ?? throw new ValidationException("Invalid email/username or password.");

        var verify = passwordHasher.VerifyHashedPassword(user, user.PasswordHash, dto.Password);
        if (verify == PasswordVerificationResult.Failed)
            throw new ValidationException("Invalid email/username or password.");

        var customer = await db.Customers
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Email.ToLower() == user.UserName.ToLower(), ct);

        if (customer is not null && !customer.IsActive)
            throw new BusinessRuleException("This customer account is deactivated.");

        return new LoginResponseDto
        {
            AppUserId = user.AppUserId,
            UserName = user.UserName,
            Email = customer?.Email ?? user.UserName,
            CustomerName = customer is null ? user.UserName : $"{customer.FirstName} {customer.LastName}".Trim(),
            Role = user.Role,
            CustomerId = customer?.CustomerId,
            Message = "Login successful."
        };
    }

    public async Task<CustomerDto> GetCustomerByIdAsync(int customerId, CancellationToken ct = default)
    {
        var customer = await db.Customers
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.CustomerId == customerId, ct)
            ?? throw new NotFoundException($"Customer {customerId} was not found.");

        return MapCustomer(customer);
    }

    public async Task<CustomerDto> UpdateProfileAsync(int customerId, UpdateCustomerProfileDto dto, CancellationToken ct = default)
    {
        var customer = await db.Customers
            .FirstOrDefaultAsync(c => c.CustomerId == customerId, ct)
            ?? throw new NotFoundException($"Customer {customerId} was not found.");

        if (!string.IsNullOrWhiteSpace(dto.FirstName))
            customer.FirstName = dto.FirstName.Trim();

        if (!string.IsNullOrWhiteSpace(dto.LastName))
            customer.LastName = dto.LastName.Trim();

        if (!string.IsNullOrWhiteSpace(dto.Phone))
            customer.Phone = dto.Phone.Trim();

        if (!string.IsNullOrWhiteSpace(dto.CommunicationPreference))
            customer.CommunicationPreference = dto.CommunicationPreference.Trim();

        var resolvedAddress = dto.ResolveAddressOrNull();
        if (resolvedAddress is not null)
        {
            if (dto.AddressLine1 is not null || dto.Address is not null)
                customer.AddressLine1 = resolvedAddress.Line1;
            if (dto.City is not null || dto.Address is not null)
                customer.City = resolvedAddress.City;
            if (dto.State is not null || dto.Address is not null)
                customer.State = resolvedAddress.State;
            if (dto.ZipCode is not null || dto.Address is not null)
                customer.ZipCode = resolvedAddress.ZipCode;
        }

        await db.SaveChangesAsync(ct);
        logger.LogInformation("Updated profile for customer {CustomerId}.", customerId);
        return MapCustomer(customer);
    }

    public async Task DeleteCustomerAsync(int customerId, CancellationToken ct = default)
    {
        var customer = await db.Customers
            .Include(c => c.Policies)
            .Include(c => c.Pets)
            .FirstOrDefaultAsync(c => c.CustomerId == customerId, ct)
            ?? throw new NotFoundException($"Customer {customerId} was not found.");

        var canDelete = customer.Policies.All(p =>
            p.Status is PolicyStatuses.Cancelled or PolicyStatuses.Expired or PolicyStatuses.Inactive);

        if (!canDelete)
            throw new BusinessRuleException("Customer cannot be deleted while active or pending policies exist.");

        if (customer.Policies.Count > 0 || await db.Quotes.AnyAsync(q => q.CustomerId == customerId, ct))
        {
            customer.IsActive = false;
            foreach (var pet in customer.Pets)
                pet.IsActive = false;
        }
        else
        {
            db.Customers.Remove(customer);
        }

        await db.SaveChangesAsync(ct);
        logger.LogInformation("Deleted/deactivated customer {CustomerId}.", customerId);
    }

    public async Task<PetDto> AddPetAsync(int customerId, CreatePetDto dto, CancellationToken ct = default)
    {
        var customer = await db.Customers.FirstOrDefaultAsync(c => c.CustomerId == customerId, ct)
            ?? throw new NotFoundException($"Customer {customerId} was not found.");

        if (!customer.IsActive)
            throw new BusinessRuleException("Pets can only be added to an active customer account.");

        var dob = dto.DateOfBirth.Date;
        if (dob > DateTime.UtcNow.Date)
            throw new ValidationException("Pet date of birth cannot be in the future.");

        var petName = dto.PetName.Trim();
        var species = dto.Species.Trim();

        var duplicateExists = await db.Pets.AnyAsync(p =>
            p.CustomerId == customerId &&
            p.IsActive &&
            p.PetName.ToLower() == petName.ToLower() &&
            p.Species.ToLower() == species.ToLower(), ct);

        if (duplicateExists)
            throw new ConflictException($"An active pet named '{petName}' ({species}) already exists for customer {customerId}.");

        var pet = new Pet
        {
            CustomerId = customerId,
            PetName = petName,
            Species = species,
            Breed = dto.Breed.Trim(),
            DateOfBirth = dob,
            Gender = string.IsNullOrWhiteSpace(dto.Gender) ? "Unknown" : dto.Gender.Trim(),
            HasPreExistingCondition = dto.HasPreExistingCondition,
            IsActive = true,
            Weight = dto.Weight,
            VaccinationStatus = string.IsNullOrWhiteSpace(dto.VaccinationStatus) ? "Unknown" : dto.VaccinationStatus.Trim(),
            MicrochipNumber = dto.MicrochipNumber.Trim(),
            Color = string.IsNullOrWhiteSpace(dto.Color) ? "Unknown" : dto.Color.Trim()
        };

        db.Pets.Add(pet);
        await db.SaveChangesAsync(ct);

        logger.LogInformation("Added pet {PetId} for customer {CustomerId}.", pet.PetId, customerId);
        return MapPet(pet, "No Policy");
    }

    public async Task<IReadOnlyList<PetDto>> GetPetsAsync(int customerId, CancellationToken ct = default)
    {
        if (!await db.Customers.AnyAsync(c => c.CustomerId == customerId, ct))
            throw new NotFoundException($"Customer {customerId} was not found.");

        var pets = await db.Pets
            .AsNoTracking()
            .Where(p => p.CustomerId == customerId)
            .Include(p => p.Policies)
            .OrderByDescending(p => p.IsActive)
            .ThenBy(p => p.PetName)
            .ToListAsync(ct);

        var utcNow = DateTime.UtcNow;
        return pets.Select(p =>
        {
            var latestPolicyStatus = p.Policies
                .OrderByDescending(pol => pol.EndDate)
                .Select(pol => policyService.DeriveStatus(pol, utcNow))
                .FirstOrDefault() ?? "No Policy";
            return MapPet(p, latestPolicyStatus);
        }).ToList();
    }

    public async Task<PetDto> UpdatePetAsync(int customerId, int petId, UpdatePetDto dto, CancellationToken ct = default)
    {
        var pet = await db.Pets
            .Include(p => p.Policies)
            .FirstOrDefaultAsync(p => p.CustomerId == customerId && p.PetId == petId, ct)
            ?? throw new NotFoundException($"Pet {petId} for customer {customerId} was not found.");

        var dob = dto.DateOfBirth.Date;
        if (dob > DateTime.UtcNow.Date)
            throw new ValidationException("Pet date of birth cannot be in the future.");

        var petName = dto.PetName.Trim();
        var species = dto.Species.Trim();
        if (dto.IsActive)
        {
            var duplicate = await db.Pets.AnyAsync(p =>
                p.CustomerId == customerId &&
                p.PetId != petId &&
                p.IsActive &&
                p.PetName.ToLower() == petName.ToLower() &&
                p.Species.ToLower() == species.ToLower(), ct);

            if (duplicate)
                throw new ConflictException($"Another active pet named '{petName}' ({species}) already exists for this customer.");
        }

        pet.PetName = petName;
        pet.Species = species;
        pet.Breed = dto.Breed.Trim();
        pet.DateOfBirth = dob;
        pet.Gender = string.IsNullOrWhiteSpace(dto.Gender) ? "Unknown" : dto.Gender.Trim();
        pet.HasPreExistingCondition = dto.HasPreExistingCondition;
        pet.IsActive = dto.IsActive;
        pet.Weight = dto.Weight;
        pet.VaccinationStatus = string.IsNullOrWhiteSpace(dto.VaccinationStatus) ? "Unknown" : dto.VaccinationStatus.Trim();
        pet.MicrochipNumber = dto.MicrochipNumber.Trim();
        pet.Color = string.IsNullOrWhiteSpace(dto.Color) ? "Unknown" : dto.Color.Trim();

        await db.SaveChangesAsync(ct);
        var status = pet.Policies
            .OrderByDescending(x => x.EndDate)
            .Select(x => policyService.DeriveStatus(x, DateTime.UtcNow))
            .FirstOrDefault() ?? "No Policy";
        return MapPet(pet, status);
    }

    public async Task<PetDto?> DeleteOrDeactivatePetAsync(int customerId, int petId, bool deactivateOnly, CancellationToken ct = default)
    {
        var pet = await db.Pets
            .Include(p => p.Policies)
            .Include(p => p.Quotes)
            .FirstOrDefaultAsync(p => p.CustomerId == customerId && p.PetId == petId, ct)
            ?? throw new NotFoundException($"Pet {petId} for customer {customerId} was not found.");

        var hasActivePolicy = pet.Policies.Any(p =>
            p.Status == PolicyStatuses.Active ||
            p.Status == PolicyStatuses.ExpiringSoon ||
            p.Status == PolicyStatuses.Pending);

        if (!deactivateOnly && hasActivePolicy)
            throw new BusinessRuleException("A pet with an active policy cannot be deleted; deactivate it instead.");

        if (deactivateOnly || pet.Policies.Count > 0 || pet.Quotes.Count > 0)
        {
            pet.IsActive = false;
            await db.SaveChangesAsync(ct);
            var status = pet.Policies
                .OrderByDescending(x => x.EndDate)
                .Select(x => policyService.DeriveStatus(x, DateTime.UtcNow))
                .FirstOrDefault() ?? "No Policy";
            return MapPet(pet, status);
        }

        db.Pets.Remove(pet);
        await db.SaveChangesAsync(ct);
        return null;
    }

    public async Task<CustomerDashboardDto> GetDashboardAsync(int customerId, CancellationToken ct = default)
    {
        var customer = await db.Customers
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.CustomerId == customerId, ct)
            ?? throw new NotFoundException($"Customer {customerId} was not found.");

        var pets = await GetPetsAsync(customerId, ct);
        var policies = await GetCustomerPoliciesAsync(customerId, ct);
        var quotes = await GetCustomerQuotesAsync(customerId, ct);
        var claims = await GetCustomerClaimsAsync(customerId, ct);

        var openClaimsCount = claims.Count(c => !ClaimStatuses.FinalizedStatuses.Contains(c.Status));
        var activePolicies = policies.Where(p => p.Status is PolicyStatuses.Active or PolicyStatuses.ExpiringSoon).ToList();
        var expiringSoonCount = policies.Count(p => p.Status == PolicyStatuses.ExpiringSoon);
        var pendingQuotesCount = quotes.Count(q => q.Status is QuoteStatus.Active or QuoteStatus.Approved);

        var notifications = new List<string>();
        foreach (var exp in policies.Where(p => p.Status == PolicyStatuses.ExpiringSoon))
            notifications.Add($"Policy {exp.PolicyNumber} for {exp.PetName} expires on {exp.ExpiryDate:yyyy-MM-dd}.");
        foreach (var qt in quotes.Where(q => q.Status == QuoteStatus.Active))
            notifications.Add($"Quote {qt.QuoteNumber} for {qt.PetName} is ready for approval (${qt.FinalPremium:F2}/mo).");
        foreach (var clm in claims.Where(c => c.Status == ClaimStatuses.MoreInfoRequired))
            notifications.Add($"Claim {clm.ClaimNumber} requires additional information.");

        return new CustomerDashboardDto
        {
            CustomerId = customer.CustomerId,
            CustomerName = $"{customer.FirstName} {customer.LastName}".Trim(),
            Email = customer.Email,
            PetsCount = pets.Count(p => p.IsActive),
            ActivePoliciesCount = activePolicies.Count,
            OpenClaimsCount = openClaimsCount,
            ExpiringSoonPoliciesCount = expiringSoonCount,
            PendingQuotesCount = pendingQuotesCount,
            TotalAnnualCoverage = activePolicies.Sum(p => p.AnnualLimit),
            TotalApprovedReimbursements = claims.Sum(c => c.ApprovedAmount),
            Pets = pets.ToList(),
            Policies = policies.ToList(),
            Quotes = quotes.ToList(),
            RecentClaims = claims.Take(10).ToList(),
            Notifications = notifications
        };
    }

    public async Task<IReadOnlyList<CustomerPolicySummaryDto>> GetCustomerPoliciesAsync(int customerId, CancellationToken ct = default)
    {
        var customer = await db.Customers
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.CustomerId == customerId, ct)
            ?? throw new NotFoundException($"Customer {customerId} was not found.");

        var normalizedEmail = customer.Email.ToLowerInvariant();
        var policies = await db.Policies
            .AsNoTracking()
            .Where(p => p.CustomerId == customerId || p.CustomerEmail.ToLower() == normalizedEmail)
            .Include(p => p.Pet)
            .Include(p => p.Quote)
            .Include(p => p.Coverages)
            .Include(p => p.Claims)
            .OrderByDescending(p => p.EndDate)
            .ToListAsync(ct);

        var utcNow = DateTime.UtcNow;
        return policies.Select(p => MapCustomerPolicy(p, utcNow)).ToList();
    }

    public async Task<CustomerPolicySummaryDto> CreateCustomerPolicyAsync(int customerId, CreateCustomerPolicyDto dto, CancellationToken ct = default)
    {
        var customer = await db.Customers
            .FirstOrDefaultAsync(c => c.CustomerId == customerId, ct)
            ?? throw new NotFoundException($"Customer {customerId} was not found.");

        Quote? quote = null;
        if (dto.QuoteId.HasValue)
        {
            quote = await db.Quotes
                .Include(q => q.Pet)
                .Include(q => q.Coverage)
                .FirstOrDefaultAsync(q => q.QuoteId == dto.QuoteId.Value && q.CustomerId == customerId, ct)
                ?? throw new NotFoundException($"Quote {dto.QuoteId.Value} for customer {customerId} was not found.");
        }
        else if (!string.IsNullOrWhiteSpace(dto.QuoteNumber))
        {
            quote = await db.Quotes
                .Include(q => q.Pet)
                .Include(q => q.Coverage)
                .FirstOrDefaultAsync(q => q.QuoteNumber.ToLower() == dto.QuoteNumber.Trim().ToLower() && q.CustomerId == customerId, ct)
                ?? throw new NotFoundException($"Quote '{dto.QuoteNumber}' for customer {customerId} was not found.");
        }

        Pet pet;
        if (quote is not null)
        {
            if (quote.Status == QuoteStatus.Converted || await db.Policies.AnyAsync(p => p.QuoteId == quote.QuoteId, ct))
                throw new ConflictException($"Quote '{quote.QuoteNumber}' has already been converted into a policy.");
            pet = quote.Pet;
        }
        else if (dto.PetId.HasValue)
        {
            pet = await db.Pets.FirstOrDefaultAsync(p => p.PetId == dto.PetId.Value && p.CustomerId == customerId, ct)
                ?? throw new NotFoundException($"Pet {dto.PetId.Value} for customer {customerId} was not found.");
        }
        else
        {
            throw new ValidationException("Either QuoteId/QuoteNumber or PetId is required to create a policy.");
        }

        var startDate = dto.StartDate.Date;
        var endDate = dto.EndDate?.Date ?? startDate.AddYears(1);
        if (endDate <= startDate)
            throw new ValidationException("Policy end date must be after start date.");

        var coverageType = quote?.CoverageType ?? dto.CoverageType;
        var annualLimit = quote?.AnnualLimit ?? dto.AnnualLimit;
        var deductible = quote?.Deductible ?? dto.Deductible;
        var reimbursement = quote?.ReimbursementPct ?? dto.ReimbursementPct;
        var premium = dto.Premium ?? quote?.AnnualPremium ?? 480m;
        var paymentFrequency = quote?.PaymentFrequency ?? dto.PaymentFrequency;
        var petAge = Math.Max(0, DateTimeHelper.CalculateAgeInYears(pet.DateOfBirth));

        var policy = new Policy
        {
            PolicyNumber = DateTimeHelper.GenerateCode("POL"),
            StartDate = startDate,
            EndDate = endDate,
            Status = startDate > DateTime.UtcNow.Date ? PolicyStatuses.Pending : PolicyStatuses.Active,
            CustomerId = customer.CustomerId,
            PetId = pet.PetId,
            QuoteId = quote?.QuoteId,
            QuoteNumber = quote?.QuoteNumber ?? string.Empty,
            CustomerRef = $"CUST-{customer.CustomerId}",
            CustomerName = $"{customer.FirstName} {customer.LastName}".Trim(),
            CustomerEmail = customer.Email,
            CustomerPhone = customer.Phone,
            PetRef = $"PET-{pet.PetId}",
            PaymentFrequency = string.IsNullOrWhiteSpace(paymentFrequency) ? "Monthly" : paymentFrequency.Trim(),
            Premium = premium,
            Age = petAge,
            PetName = pet.PetName,
            PetType = pet.Species,
            Breed = pet.Breed,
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
                    Notes = quote is not null
                        ? $"Issued from quote {quote.QuoteNumber}."
                        : $"Direct policy issued for {pet.PetName}."
                }
            ]
        };

        if (quote is not null)
            quote.Status = QuoteStatus.Converted;

        db.Policies.Add(policy);
        await db.SaveChangesAsync(ct);

        return MapCustomerPolicy(policy, DateTime.UtcNow);
    }

    public async Task<CustomerPolicySummaryDto> DeactivateCustomerPolicyAsync(int customerId, int policyId, CancellationToken ct = default)
    {
        var policy = await db.Policies
            .Include(p => p.Pet)
            .Include(p => p.Quote)
            .Include(p => p.Coverages)
            .Include(p => p.Claims)
            .FirstOrDefaultAsync(p => p.PolicyId == policyId && p.CustomerId == customerId, ct)
            ?? throw new NotFoundException($"Policy {policyId} for customer {customerId} was not found.");

        policy.Status = PolicyStatuses.Cancelled;
        policy.Transactions.Add(new PolicyTransaction
        {
            TransactionType = "Deactivate",
            EffectiveDate = DateTime.UtcNow,
            Notes = "Policy deactivated from customer portal."
        });

        await db.SaveChangesAsync(ct);
        return MapCustomerPolicy(policy, DateTime.UtcNow);
    }

    public async Task DeleteCustomerPolicyAsync(int customerId, int policyId, CancellationToken ct = default)
    {
        var policy = await db.Policies
            .Include(p => p.Claims)
            .FirstOrDefaultAsync(p => p.PolicyId == policyId && p.CustomerId == customerId, ct)
            ?? throw new NotFoundException($"Policy {policyId} for customer {customerId} was not found.");

        if (policy.Claims.Count > 0)
            throw new BusinessRuleException("Cannot delete a policy that has submitted claims; deactivate it instead.");

        db.Policies.Remove(policy);
        await db.SaveChangesAsync(ct);
    }

    public async Task<IReadOnlyList<QuoteDto>> GetCustomerQuotesAsync(int customerId, CancellationToken ct = default)
    {
        var customer = await db.Customers
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.CustomerId == customerId, ct)
            ?? throw new NotFoundException($"Customer {customerId} was not found.");

        var normalizedEmail = customer.Email.ToLowerInvariant();
        var quotes = await db.Quotes
            .AsNoTracking()
            .Where(q => q.CustomerId == customerId || q.CustomerEmail.ToLower() == normalizedEmail)
            .Include(q => q.Customer)
            .Include(q => q.Pet)
            .Include(q => q.Coverage)
            .OrderByDescending(q => q.CreatedDate)
            .ToListAsync(ct);

        var utcNow = DateTime.UtcNow;
        return quotes.Select(q =>
        {
            var effectiveStatus = q.Status is QuoteStatus.Converted or QuoteStatus.Cancelled or QuoteStatus.Expired
                ? q.Status
                : (q.ExpiryDate <= utcNow ? QuoteStatus.Expired : q.Status);

            return new QuoteDto
            {
                QuoteId = q.QuoteId,
                QuoteNumber = q.QuoteNumber,
                CustomerId = q.CustomerId,
                CustomerName = string.IsNullOrWhiteSpace(q.CustomerName) ? $"{q.Customer.FirstName} {q.Customer.LastName}".Trim() : q.CustomerName,
                CustomerEmail = string.IsNullOrWhiteSpace(q.CustomerEmail) ? q.Customer.Email : q.CustomerEmail,
                CustomerPhone = string.IsNullOrWhiteSpace(q.CustomerPhone) ? q.Customer.Phone : q.CustomerPhone,
                PetId = q.PetId,
                PetName = string.IsNullOrWhiteSpace(q.PetName) ? q.Pet.PetName : q.PetName,
                Species = string.IsNullOrWhiteSpace(q.PetType) ? q.Pet.Species : q.PetType,
                Breed = string.IsNullOrWhiteSpace(q.Breed) ? q.Pet.Breed : q.Breed,
                PetAge = q.Age > 0 ? q.Age : DateTimeHelper.CalculateAgeInYears(q.Pet.DateOfBirth),
                CreatedDate = q.CreatedDate,
                ExpiryDate = q.ExpiryDate,
                Status = effectiveStatus,
                PaymentFrequency = q.PaymentFrequency,
                BasePremium = q.BasePremium,
                AgeAdjustment = q.AgeAdjustment,
                WellnessAmount = q.WellnessAmount,
                DiscountAmount = q.DiscountAmount,
                FinalPremium = q.FinalPremium,
                AnnualPremium = q.AnnualPremium,
                Coverage = new QuoteCoverageDto
                {
                    QuoteCoverageId = q.Coverage?.QuoteCoverageId ?? 0,
                    CoverageType = string.IsNullOrWhiteSpace(q.CoverageType) ? "Comprehensive" : q.CoverageType,
                    AnnualLimit = q.Coverage?.AnnualLimit ?? q.AnnualLimit,
                    Deductible = q.Coverage?.Deductible ?? q.Deductible,
                    ReimbursementPct = q.Coverage?.ReimbursementPct ?? q.ReimbursementPct,
                    Wellness = q.Coverage?.Wellness ?? q.WellnessAmount > 0
                }
            };
        }).ToList();
    }

    public async Task<IReadOnlyList<CustomerClaimSummaryDto>> GetCustomerClaimsAsync(int customerId, CancellationToken ct = default)
    {
        var customer = await db.Customers
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.CustomerId == customerId, ct)
            ?? throw new NotFoundException($"Customer {customerId} was not found.");

        var normalizedEmail = customer.Email.ToLowerInvariant();
        var claims = await db.Claims
            .AsNoTracking()
            .Where(c => c.Policy.CustomerId == customerId || c.Policy.CustomerEmail.ToLower() == normalizedEmail)
            .Include(c => c.Policy).ThenInclude(p => p.Pet)
            .Include(c => c.Items)
            .Include(c => c.Decisions)
            .Include(c => c.Documents)
            .OrderByDescending(c => c.TreatmentDate)
            .ThenByDescending(c => c.CreatedDate)
            .ToListAsync(ct);

        return claims.Select(c => new CustomerClaimSummaryDto
        {
            ClaimId = c.ClaimId,
            ClaimNumber = c.ClaimNumber,
            PolicyId = c.PolicyId,
            PolicyNumber = c.Policy.PolicyNumber ?? $"POL-{c.PolicyId}",
            PetId = c.Policy.PetId ?? 0,
            PetName = !string.IsNullOrWhiteSpace(c.Policy.Pet?.PetName) ? c.Policy.Pet.PetName : c.Policy.PetName,
            TreatmentDate = c.TreatmentDate,
            Clinic = c.Clinic,
            Diagnosis = c.Diagnosis,
            TreatmentDescription = c.TreatmentDescription,
            InvoiceNumber = c.InvoiceNumber,
            ClaimedAmount = c.ClaimedAmount,
            ApprovedAmount = c.ApprovedAmount,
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
        }).ToList();
    }

    private CustomerPolicySummaryDto MapCustomerPolicy(Policy p, DateTime utcNow)
    {
        var cov = p.Coverages.FirstOrDefault();
        var annualLimit = cov?.AnnualLimit ?? p.AnnualLimit ?? 10000m;
        var usedLimit = p.Claims
            .Where(c => c.Status is ClaimStatuses.Approved or ClaimStatuses.PartiallyApproved)
            .Sum(c => c.ApprovedAmount);

        return new CustomerPolicySummaryDto
        {
            PolicyId = p.PolicyId,
            PolicyNumber = p.PolicyNumber ?? $"POL-{p.PolicyId}",
            QuoteId = p.QuoteId,
            QuoteNumber = p.Quote?.QuoteNumber ?? p.QuoteNumber,
            PetId = p.PetId ?? 0,
            PetName = p.Pet?.PetName ?? p.PetName,
            Species = p.Pet?.Species ?? p.PetType,
            Breed = p.Pet?.Breed ?? p.Breed,
            EffectiveDate = p.StartDate,
            ExpiryDate = p.EndDate,
            PaymentFrequency = p.PaymentFrequency,
            Premium = p.Premium,
            Status = policyService.DeriveStatus(p, utcNow),
            CoverageType = cov?.CoverageType ?? p.Coverage ?? "Comprehensive",
            AnnualLimit = annualLimit,
            Deductible = cov?.Deductible ?? p.Deductible ?? 250m,
            ReimbursementPct = cov?.ReimbursementPct ?? p.ReimbursementPercentage ?? 80m,
            UsedAnnualLimit = usedLimit,
            RemainingAnnualLimit = Math.Max(0m, annualLimit - usedLimit)
        };
    }

    private static CustomerDto MapCustomer(Customer customer) => new()
    {
        CustomerId = customer.CustomerId,
        FirstName = customer.FirstName,
        LastName = customer.LastName,
        Email = customer.Email,
        Phone = customer.Phone,
        AddressLine1 = customer.AddressLine1,
        City = customer.City,
        State = customer.State,
        ZipCode = customer.ZipCode,
        CommunicationPreference = customer.CommunicationPreference,
        IsActive = customer.IsActive,
        Addresses = string.IsNullOrWhiteSpace(customer.AddressLine1)
            ? []
            :
            [
                new AddressDto
                {
                    AddressId = customer.CustomerId,
                    Line1 = customer.AddressLine1,
                    City = customer.City,
                    State = customer.State,
                    ZipCode = customer.ZipCode,
                    IsPrimary = true
                }
            ]
    };

    private static PetDto MapPet(Pet pet, string policyStatus) => new()
    {
        PetId = pet.PetId,
        CustomerId = pet.CustomerId,
        PetName = pet.PetName,
        Species = pet.Species,
        Breed = pet.Breed,
        DateOfBirth = pet.DateOfBirth,
        AgeInYears = Math.Max(0, DateTimeHelper.CalculateAgeInYears(pet.DateOfBirth)),
        Gender = pet.Gender,
        HasPreExistingCondition = pet.HasPreExistingCondition,
        IsActive = pet.IsActive,
        Weight = pet.Weight,
        VaccinationStatus = pet.VaccinationStatus,
        MicrochipNumber = pet.MicrochipNumber,
        Color = pet.Color,
        PolicyStatus = policyStatus
    };
}
