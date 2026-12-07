using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace CustomerPetPortal.API.Application.DTOs;

public class AddressInputDto
{
    [Required, MaxLength(250)]
    public string Line1 { get; set; } = string.Empty;

    [Required, MaxLength(100)]
    public string City { get; set; } = string.Empty;

    [Required, MaxLength(50)]
    public string State { get; set; } = string.Empty;

    [Required, MaxLength(20)]
    public string ZipCode { get; set; } = string.Empty;
}

public class AddressDto : AddressInputDto
{
    public int AddressId { get; set; }
    public bool IsPrimary { get; set; }
}

public class RegisterCustomerDto : IValidatableObject
{
    [Required, StringLength(50)]
    public string FirstName { get; set; } = string.Empty;

    [Required, StringLength(50)]
    public string LastName { get; set; } = string.Empty;

    [Required, EmailAddress, MaxLength(255)]
    public string Email { get; set; } = string.Empty;

    [Required, Phone, MaxLength(30)]
    public string Phone { get; set; } = string.Empty;

    [Required, MaxLength(50)]
    public string CommunicationPreference { get; set; } = "Email";

    [MaxLength(250)]
    public string? AddressLine1 { get; set; }

    [MaxLength(100)]
    public string? City { get; set; }

    [MaxLength(50)]
    public string? State { get; set; }

    [MaxLength(20)]
    public string? ZipCode { get; set; }

    public AddressInputDto? Address { get; set; }

    [Required, MinLength(6)]
    public string Password { get; set; } = string.Empty;

    [Required, Compare(nameof(Password), ErrorMessage = "Password and confirmation must match.")]
    public string ConfirmPassword { get; set; } = string.Empty;

    public AddressInputDto ResolveAddress() => new()
    {
        Line1 = (AddressLine1 ?? Address?.Line1 ?? string.Empty).Trim(),
        City = (City ?? Address?.City ?? string.Empty).Trim(),
        State = (State ?? Address?.State ?? string.Empty).Trim(),
        ZipCode = (ZipCode ?? Address?.ZipCode ?? string.Empty).Trim()
    };

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        var addr = ResolveAddress();
        if (string.IsNullOrWhiteSpace(addr.Line1))
            yield return new ValidationResult("AddressLine1 is required.", [nameof(AddressLine1)]);
        if (string.IsNullOrWhiteSpace(addr.City))
            yield return new ValidationResult("City is required.", [nameof(City)]);
        if (string.IsNullOrWhiteSpace(addr.State))
            yield return new ValidationResult("State is required.", [nameof(State)]);
        if (string.IsNullOrWhiteSpace(addr.ZipCode))
            yield return new ValidationResult("ZipCode is required.", [nameof(ZipCode)]);
    }
}

public class LoginRequestDto : IValidatableObject
{
    public string? UserName { get; set; }

    [JsonPropertyName("email")]
    public string? Email { get; set; }

    [Required]
    public string Password { get; set; } = string.Empty;

    public string ResolveUserName() => (UserName ?? Email ?? string.Empty).Trim();

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (string.IsNullOrWhiteSpace(ResolveUserName()))
            yield return new ValidationResult("Email or username is required.", [nameof(UserName)]);
    }
}

public class LoginResponseDto
{
    public int AppUserId { get; set; }
    public string UserName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string CustomerName { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public int? CustomerId { get; set; }
    public string Message { get; set; } = "Login successful.";
}

public class UpdateCustomerProfileDto
{
    [StringLength(50)]
    public string? FirstName { get; set; }

    [StringLength(50)]
    public string? LastName { get; set; }

    [Phone, MaxLength(30)]
    public string Phone { get; set; } = string.Empty;

    [MaxLength(50)]
    public string CommunicationPreference { get; set; } = "Email";

    [MaxLength(250)]
    public string? AddressLine1 { get; set; }

    [MaxLength(100)]
    public string? City { get; set; }

    [MaxLength(50)]
    public string? State { get; set; }

    [MaxLength(20)]
    public string? ZipCode { get; set; }

    public AddressInputDto? Address { get; set; }

    public AddressInputDto? ResolveAddressOrNull()
    {
        if (Address is not null)
        {
            return new AddressInputDto
            {
                Line1 = Address.Line1.Trim(),
                City = Address.City.Trim(),
                State = Address.State.Trim(),
                ZipCode = Address.ZipCode.Trim()
            };
        }

        if (AddressLine1 is null && City is null && State is null && ZipCode is null)
            return null;

        return new AddressInputDto
        {
            Line1 = (AddressLine1 ?? string.Empty).Trim(),
            City = (City ?? string.Empty).Trim(),
            State = (State ?? string.Empty).Trim(),
            ZipCode = (ZipCode ?? string.Empty).Trim()
        };
    }
}

public class CustomerDto
{
    public int CustomerId { get; set; }
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string AddressLine1 { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
    public string State { get; set; } = string.Empty;
    public string ZipCode { get; set; } = string.Empty;
    public string CommunicationPreference { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public List<AddressDto> Addresses { get; set; } = [];
}

public class CreatePetDto
{
    [Required, MaxLength(100)]
    public string PetName { get; set; } = string.Empty;

    [Required, MaxLength(50)]
    public string Species { get; set; } = string.Empty;

    [MaxLength(100)]
    public string Breed { get; set; } = string.Empty;

    [Required]
    public DateTime DateOfBirth { get; set; }

    [MaxLength(20)]
    public string Gender { get; set; } = "Unknown";

    public bool HasPreExistingCondition { get; set; }

    [Range(0, 500)]
    public decimal Weight { get; set; }

    [MaxLength(50)]
    public string VaccinationStatus { get; set; } = "UpToDate";

    [MaxLength(100)]
    public string MicrochipNumber { get; set; } = string.Empty;

    [MaxLength(50)]
    public string Color { get; set; } = "Unknown";
}

public class UpdatePetDto : CreatePetDto
{
    public bool IsActive { get; set; } = true;
}

public class PetDto
{
    public int PetId { get; set; }
    public int CustomerId { get; set; }
    public string PetName { get; set; } = string.Empty;
    public string Species { get; set; } = string.Empty;
    public string Breed { get; set; } = string.Empty;
    public DateTime DateOfBirth { get; set; }
    public int AgeInYears { get; set; }
    public string Gender { get; set; } = string.Empty;
    public bool HasPreExistingCondition { get; set; }
    public bool IsActive { get; set; }
    public decimal Weight { get; set; }
    public string VaccinationStatus { get; set; } = string.Empty;
    public string MicrochipNumber { get; set; } = string.Empty;
    public string Color { get; set; } = string.Empty;
    public string PolicyStatus { get; set; } = "No Policy";
}

public class CreateCustomerPolicyDto
{
    public int? QuoteId { get; set; }
    public string? QuoteNumber { get; set; }
    public int? PetId { get; set; }
    public DateTime StartDate { get; set; } = DateTime.UtcNow.Date;
    public DateTime? EndDate { get; set; }
    public string PaymentFrequency { get; set; } = "Monthly";
    public string CoverageType { get; set; } = "Comprehensive";
    public decimal AnnualLimit { get; set; } = 10000m;
    public decimal Deductible { get; set; } = 250m;
    public decimal ReimbursementPct { get; set; } = 80m;
    public decimal? Premium { get; set; }
}

public class CustomerPolicySummaryDto
{
    public int PolicyId { get; set; }
    public string PolicyNumber { get; set; } = string.Empty;
    public int? QuoteId { get; set; }
    public string QuoteNumber { get; set; } = string.Empty;
    public int PetId { get; set; }
    public string PetName { get; set; } = string.Empty;
    public string Species { get; set; } = string.Empty;
    public string Breed { get; set; } = string.Empty;
    public DateTime EffectiveDate { get; set; }
    public DateTime ExpiryDate { get; set; }
    public string PaymentFrequency { get; set; } = string.Empty;
    public decimal Premium { get; set; }
    public string Status { get; set; } = string.Empty;
    public string CoverageType { get; set; } = string.Empty;
    public decimal AnnualLimit { get; set; }
    public decimal Deductible { get; set; }
    public decimal ReimbursementPct { get; set; }
    public decimal UsedAnnualLimit { get; set; }
    public decimal RemainingAnnualLimit { get; set; }
}

public class CustomerClaimSummaryDto
{
    public int ClaimId { get; set; }
    public string ClaimNumber { get; set; } = string.Empty;
    public int PolicyId { get; set; }
    public string PolicyNumber { get; set; } = string.Empty;
    public int PetId { get; set; }
    public string PetName { get; set; } = string.Empty;
    public DateTime TreatmentDate { get; set; }
    public string Clinic { get; set; } = string.Empty;
    public string Diagnosis { get; set; } = string.Empty;
    public string TreatmentDescription { get; set; } = string.Empty;
    public string InvoiceNumber { get; set; } = string.Empty;
    public decimal ClaimedAmount { get; set; }
    public decimal ApprovedAmount { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTime CreatedDate { get; set; }
    public List<ClaimItemDto> Items { get; set; } = [];
    public List<ClaimDecisionDto> Decisions { get; set; } = [];
    public List<ClaimDocumentDto> Documents { get; set; } = [];
}

public class CustomerDashboardDto
{
    public int CustomerId { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public int PetsCount { get; set; }
    public int ActivePoliciesCount { get; set; }
    public int OpenClaimsCount { get; set; }
    public int ExpiringSoonPoliciesCount { get; set; }
    public int PendingQuotesCount { get; set; }
    public decimal TotalAnnualCoverage { get; set; }
    public decimal TotalApprovedReimbursements { get; set; }
    public List<PetDto> Pets { get; set; } = [];
    public List<CustomerPolicySummaryDto> Policies { get; set; } = [];
    public List<QuoteDto> Quotes { get; set; } = [];
    public List<CustomerClaimSummaryDto> RecentClaims { get; set; } = [];
    public List<string> Notifications { get; set; } = [];
}
