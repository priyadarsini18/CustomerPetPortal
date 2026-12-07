using System.ComponentModel.DataAnnotations;

namespace CustomerPetPortal.API.Application.DTOs;

public class PolicyCoverageDto
{
    public int PolicyCoverageId { get; set; }

    [Required, MaxLength(100)]
    public string CoverageType { get; set; } = "Comprehensive";

    [Range(1000, 100000)]
    public decimal AnnualLimit { get; set; }

    [Range(0, 5000)]
    public decimal Deductible { get; set; }

    [Range(50, 100)]
    public decimal ReimbursementPct { get; set; }

    public bool Wellness { get; set; }
}

public class PolicyRenewalDto
{
    public int RenewalId { get; set; }
    public DateTime PreviousEndDate { get; set; }
    public DateTime NewStartDate { get; set; }
    public DateTime NewEndDate { get; set; }
    public decimal PreviousPremium { get; set; }
    public decimal NewPremium { get; set; }
    public DateTime RenewalDate { get; set; }
}

public class PolicyTransactionDto
{
    public int TransactionId { get; set; }
    public string TransactionType { get; set; } = string.Empty;
    public DateTime EffectiveDate { get; set; }
    public string Notes { get; set; } = string.Empty;
    public DateTime CreatedDate { get; set; }
}

public class CreatePolicyDto
{
    [Required]
    public string QuoteNumber { get; set; } = string.Empty;

    public string? PolicyNumber { get; set; }

    [Required]
    public DateTime StartDate { get; set; } = DateTime.UtcNow.Date;

    public DateTime? EndDate { get; set; }

    [MaxLength(30)]
    public string PaymentFrequency { get; set; } = "Annual";

    public decimal? OverrideAnnualPremium { get; set; }
    public PolicyCoverageDto? CoverageOverride { get; set; }
}

public class UpdatePolicyDto
{
    [MaxLength(30)]
    public string? PaymentFrequency { get; set; }
    public PolicyCoverageDto? Coverage { get; set; }
    public string? Notes { get; set; }
}

public class RenewPolicyDto
{
    public DateTime? NewStartDate { get; set; }
    public DateTime? NewEndDate { get; set; }
    public decimal? NewPremium { get; set; }
    public string? Notes { get; set; }
}

public class CancelPolicyDto
{
    [Required, MaxLength(500)]
    public string Reason { get; set; } = string.Empty;

    [Required]
    public DateTime EffectiveDate { get; set; } = DateTime.UtcNow.Date;

    public string? Notes { get; set; }
}

public class PolicyDto
{
    public int PolicyId { get; set; }
    public string PolicyNumber { get; set; } = string.Empty;
    public int? QuoteId { get; set; }
    public string? QuoteNumber { get; set; }
    public int CustomerId { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public string CustomerEmail { get; set; } = string.Empty;
    public string CustomerPhone { get; set; } = string.Empty;
    public int PetId { get; set; }
    public string PetName { get; set; } = string.Empty;
    public string Species { get; set; } = string.Empty;
    public string Breed { get; set; } = string.Empty;
    public int PetAge { get; set; }
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public string PaymentFrequency { get; set; } = string.Empty;
    public decimal Premium { get; set; }
    public string Status { get; set; } = string.Empty;
    public List<PolicyCoverageDto> Coverages { get; set; } = [];
    public List<PolicyRenewalDto> Renewals { get; set; } = [];
    public List<PolicyTransactionDto> Transactions { get; set; } = [];
}

public class PolicySearchQuery
{
    public string? PolicyNumber { get; set; }
    public string? CustomerEmail { get; set; }
    public string? PetName { get; set; }
    public string? Status { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 10;
}

public class PolicyStatusSummaryDto
{
    public string Status { get; set; } = string.Empty;
    public int Count { get; set; }
    public decimal TotalPremium { get; set; }
}

public class PolicyDashboardDto
{
    public int ActivePolicies { get; set; }
    public int ExpiringSoonPolicies { get; set; }
    public int ExpiredPolicies { get; set; }
    public int CancelledPolicies { get; set; }
    public int PendingPolicies { get; set; }
    public decimal TotalWrittenPremium { get; set; }
    public List<PolicyStatusSummaryDto> PoliciesByStatus { get; set; } = [];
}
