using System.ComponentModel.DataAnnotations;

namespace CustomerPetPortal.API.Domain.Entities;

public static class ClaimStatuses
{
    public const string Submitted = "Submitted";
    public const string UnderReview = "Under Review";
    public const string Approved = "Approved";
    public const string PartiallyApproved = "Partially Approved";
    public const string Rejected = "Rejected";
    public const string MoreInfoRequired = "More Information Required";

    public static readonly HashSet<string> FinalizedStatuses = new(StringComparer.OrdinalIgnoreCase)
    {
        Approved,
        PartiallyApproved,
        Rejected
    };
}

public class Claim
{
    public int ClaimId { get; set; }

    [Required, MaxLength(50)]
    public string ClaimNumber { get; set; } = string.Empty;

    public int PolicyId { get; set; }

    public DateTime TreatmentDate { get; set; }

    [Required, MaxLength(150)]
    public string Clinic { get; set; } = string.Empty;

    [Required, MaxLength(250)]
    public string Diagnosis { get; set; } = string.Empty;

    [MaxLength(1000)]
    public string TreatmentDescription { get; set; } = string.Empty;

    public decimal ClaimedAmount { get; set; }
    public decimal ApprovedAmount { get; set; }

    [Required, MaxLength(100)]
    public string InvoiceNumber { get; set; } = string.Empty;

    [Required, MaxLength(40)]
    public string Status { get; set; } = ClaimStatuses.Submitted;

    public DateTime CreatedDate { get; set; } = DateTime.UtcNow;

    public Policy Policy { get; set; } = null!;
    public ICollection<ClaimItem> Items { get; set; } = new List<ClaimItem>();
    public ICollection<ClaimDecision> Decisions { get; set; } = new List<ClaimDecision>();
    public ICollection<ClaimDocument> Documents { get; set; } = new List<ClaimDocument>();
}
