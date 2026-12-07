using System.ComponentModel.DataAnnotations;
using CustomerPetPortal.API.Domain.Entities;

namespace CustomerPetPortal.API.Application.DTOs;

public class QuoteCoverageDto
{
    public int QuoteCoverageId { get; set; }

    [Required, MaxLength(100)]
    public string CoverageType { get; set; } = "Comprehensive";

    [Range(1000, 100000)]
    public decimal AnnualLimit { get; set; } = 10000m;

    [Range(0, 5000)]
    public decimal Deductible { get; set; } = 250m;

    [Range(50, 100)]
    public decimal ReimbursementPct { get; set; } = 80m;

    public bool Wellness { get; set; }
}

public class CreateQuoteDto
{
    public int? CustomerId { get; set; }
    public string? FirstName { get; set; }
    public string? LastName { get; set; }

    [EmailAddress]
    public string? CustomerEmail { get; set; }
    public string? CustomerPhone { get; set; }
    public string? ZipCode { get; set; }

    public int? PetId { get; set; }
    public string? PetName { get; set; }
    public string? Species { get; set; }
    public string? Breed { get; set; }
    public DateTime? DateOfBirth { get; set; }
    public int? Age { get; set; }
    public string? Gender { get; set; }
    public bool HasPreExistingCondition { get; set; }

    [MaxLength(30)]
    public string PaymentFrequency { get; set; } = "Monthly";

    [Required]
    public QuoteCoverageDto Coverage { get; set; } = new();
}

public class UpdateQuoteDto
{
    [MaxLength(30)]
    public string PaymentFrequency { get; set; } = "Monthly";

    [Required]
    public QuoteCoverageDto Coverage { get; set; } = new();
}

public class ApproveQuoteDto
{
    public bool ConvertToPolicy { get; set; } = false;
    public string? Notes { get; set; }
}

public class QuoteDto
{
    public int QuoteId { get; set; }
    public string QuoteNumber { get; set; } = string.Empty;
    public int CustomerId { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public string CustomerEmail { get; set; } = string.Empty;
    public string CustomerPhone { get; set; } = string.Empty;
    public int PetId { get; set; }
    public string PetName { get; set; } = string.Empty;
    public string Species { get; set; } = string.Empty;
    public string Breed { get; set; } = string.Empty;
    public int PetAge { get; set; }
    public DateTime CreatedDate { get; set; }
    public DateTime ExpiryDate { get; set; }
    public QuoteStatus Status { get; set; }
    public string StatusName => Status.ToString();
    public string PaymentFrequency { get; set; } = string.Empty;
    public decimal BasePremium { get; set; }
    public decimal AgeAdjustment { get; set; }
    public decimal WellnessAmount { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal FinalPremium { get; set; }
    public decimal AnnualPremium { get; set; }
    public QuoteCoverageDto Coverage { get; set; } = new();
    public string? ValidationWarning { get; set; }
}

public class QuoteSearchQuery
{
    public int? CustomerId { get; set; }
    public string? Email { get; set; }
    public string? PetName { get; set; }
    public string? Species { get; set; }
    public string? Plan { get; set; }
    public QuoteStatus? Status { get; set; }
    public decimal? MinPremium { get; set; }
    public decimal? MaxPremium { get; set; }
    public DateTime? CreatedFrom { get; set; }
    public DateTime? CreatedTo { get; set; }
    public string SortBy { get; set; } = "CreatedDate";
    public bool SortDesc { get; set; } = true;
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 25;
}

public class QuotePlanSummaryDto
{
    public string Plan { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public int Count { get; set; }
}

public class QuoteDashboardDto
{
    public int TotalQuotes { get; set; }
    public int ActiveQuotes { get; set; }
    public int ExpiredQuotes { get; set; }
    public int ConvertedQuotes { get; set; }
    public decimal AveragePremium { get; set; }
    public List<QuotePlanSummaryDto> QuotesByPlan { get; set; } = [];
    public List<QuoteDto> ExpiringSoonQuotes { get; set; } = [];
}

public class ConvertQuoteResponseDto
{
    public int QuoteId { get; set; }
    public string QuoteNumber { get; set; } = string.Empty;
    public string QuoteStatus { get; set; } = string.Empty;
    public int PolicyId { get; set; }
    public string PolicyNumber { get; set; } = string.Empty;
}
