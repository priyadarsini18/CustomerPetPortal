using System.ComponentModel.DataAnnotations;

namespace CustomerPetPortal.API.Domain.Entities;

public class ClaimDecision
{
    public int DecisionId { get; set; }
    public int ClaimId { get; set; }

    [Required, MaxLength(50)]
    public string Decision { get; set; } = string.Empty;

    public DateTime DecisionDate { get; set; } = DateTime.UtcNow;

    [MaxLength(1000)]
    public string Reason { get; set; } = string.Empty;

    public decimal ApprovedAmount { get; set; }

    public Claim Claim { get; set; } = null!;
}
