namespace CustomerPetPortal.API.Domain.Entities;

/// <summary>
/// Read-only projection mapped to the PostgreSQL "CustomerPolicies" view (merged from POC 4).
/// </summary>
public class CustomerPolicyView
{
    public int PolicyId { get; set; }
    public string PolicyNumber { get; set; } = string.Empty;
    public int CustomerId { get; set; }
    public int PetId { get; set; }
    public DateTime EffectiveDate { get; set; }
    public DateTime ExpiryDate { get; set; }
    public decimal Premium { get; set; }
    public string Status { get; set; } = string.Empty;
}

/// <summary>
/// Read-only projection mapped to the PostgreSQL "CustomerClaims" view (merged from POC 4).
/// </summary>
public class CustomerClaimView
{
    public int ClaimId { get; set; }
    public string ClaimNumber { get; set; } = string.Empty;
    public int CustomerId { get; set; }
    public int PetId { get; set; }
    public DateTime TreatmentDate { get; set; }
    public decimal ClaimedAmount { get; set; }
    public decimal ApprovedAmount { get; set; }
    public string Status { get; set; } = string.Empty;
}
