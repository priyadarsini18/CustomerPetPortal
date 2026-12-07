using System.ComponentModel.DataAnnotations;

namespace CustomerPetPortal.API.Application.DTOs;

public class ClaimItemDto
{
    public int ClaimItemId { get; set; }

    [Required, MaxLength(250)]
    public string Description { get; set; } = string.Empty;

    [Range(0.01, 1000000)]
    public decimal Amount { get; set; }

    public bool Eligible { get; set; } = true;
}

public class ClaimDecisionDto
{
    public int DecisionId { get; set; }
    public string Decision { get; set; } = string.Empty;
    public DateTime DecisionDate { get; set; }
    public string Reason { get; set; } = string.Empty;
    public decimal ApprovedAmount { get; set; }
}

public class ClaimDocumentDto
{
    public int DocumentId { get; set; }
    public string FileName { get; set; } = string.Empty;
    public string DocumentType { get; set; } = string.Empty;
    public DateTime UploadedDate { get; set; }
}

public class SubmitClaimDto
{
    [Required]
    public string PolicyNumber { get; set; } = string.Empty;

    [Required]
    public DateTime TreatmentDate { get; set; }

    [Required, MaxLength(150)]
    public string Clinic { get; set; } = string.Empty;

    [Required, MaxLength(250)]
    public string Diagnosis { get; set; } = string.Empty;

    [MaxLength(1000)]
    public string TreatmentDescription { get; set; } = string.Empty;

    [Range(0.01, 1000000)]
    public decimal ClaimedAmount { get; set; }

    [Required, MaxLength(100)]
    public string InvoiceNumber { get; set; } = string.Empty;

    public List<ClaimItemDto> Items { get; set; } = [];
    public string? DocumentName { get; set; }
    public string? DocumentType { get; set; }
}

public class UpdateClaimDto
{
    public DateTime TreatmentDate { get; set; }

    [Required, MaxLength(150)]
    public string Clinic { get; set; } = string.Empty;

    [Required, MaxLength(250)]
    public string Diagnosis { get; set; } = string.Empty;

    [MaxLength(1000)]
    public string TreatmentDescription { get; set; } = string.Empty;

    [Range(0.01, 1000000)]
    public decimal ClaimedAmount { get; set; }
}

public class ApproveClaimDto
{
    public decimal? OverrideApprovedAmount { get; set; }
    public bool PartialApproval { get; set; }
    public string? Reason { get; set; }
}

public class RejectClaimDto
{
    [Required, MaxLength(1000)]
    public string Reason { get; set; } = string.Empty;
}

public class RequestMoreInfoDto
{
    [Required, MaxLength(1000)]
    public string Reason { get; set; } = string.Empty;
}

public class ClaimEligibilityDto
{
    public string PolicyNumber { get; set; } = string.Empty;
    public bool IsEligible { get; set; }
    public string Message { get; set; } = string.Empty;
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public decimal AnnualLimit { get; set; }
    public decimal Deductible { get; set; }
    public decimal ReimbursementPct { get; set; }
    public decimal UsedAnnualLimit { get; set; }
    public decimal RemainingAnnualLimit { get; set; }
}

public class ClaimDto
{
    public int ClaimId { get; set; }
    public string ClaimNumber { get; set; } = string.Empty;
    public int PolicyId { get; set; }
    public string PolicyNumber { get; set; } = string.Empty;
    public int CustomerId { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public int PetId { get; set; }
    public string PetName { get; set; } = string.Empty;
    public DateTime TreatmentDate { get; set; }
    public string Clinic { get; set; } = string.Empty;
    public string Diagnosis { get; set; } = string.Empty;
    public string TreatmentDescription { get; set; } = string.Empty;
    public decimal ClaimedAmount { get; set; }
    public decimal CalculatedEligibleAmount { get; set; }
    public decimal ApprovedAmount { get; set; }
    public string InvoiceNumber { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public DateTime CreatedDate { get; set; }
    public List<ClaimItemDto> Items { get; set; } = [];
    public List<ClaimDecisionDto> Decisions { get; set; } = [];
    public List<ClaimDocumentDto> Documents { get; set; } = [];
}

public class ClaimSearchQuery
{
    public string? Status { get; set; }
    public string? PolicyNumber { get; set; }
    public string? Clinic { get; set; }
    public DateTime? TreatmentFrom { get; set; }
    public DateTime? TreatmentTo { get; set; }
    public decimal? MinAmount { get; set; }
    public decimal? MaxAmount { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 10;
}

public class ClaimStatusSummaryDto
{
    public string Status { get; set; } = string.Empty;
    public int Count { get; set; }
    public decimal TotalClaimed { get; set; }
    public decimal TotalApproved { get; set; }
}

public class ClaimDashboardDto
{
    public int SubmittedCount { get; set; }
    public int UnderReviewCount { get; set; }
    public int ApprovedCount { get; set; }
    public int PartiallyApprovedCount { get; set; }
    public int RejectedCount { get; set; }
    public int MoreInfoRequiredCount { get; set; }
    public decimal TotalClaimedAmount { get; set; }
    public decimal TotalApprovedAmount { get; set; }
    public decimal AverageClaimAmount { get; set; }
    public List<ClaimStatusSummaryDto> ClaimsByStatus { get; set; } = [];
    public List<ClaimDto> HighestValueClaims { get; set; } = [];
}

public class MonthlyClaimReportDto
{
    public int Year { get; set; }
    public int Month { get; set; }
    public int ClaimCount { get; set; }
    public decimal TotalClaimed { get; set; }
    public decimal TotalApproved { get; set; }
}
