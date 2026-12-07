using System.ComponentModel.DataAnnotations;

namespace CustomerPetPortal.API.Domain.Entities;

public class ClaimItem
{
    public int ClaimItemId { get; set; }
    public int ClaimId { get; set; }

    [Required, MaxLength(250)]
    public string Description { get; set; } = string.Empty;

    public decimal Amount { get; set; }
    public bool Eligible { get; set; } = true;

    public Claim Claim { get; set; } = null!;
}
