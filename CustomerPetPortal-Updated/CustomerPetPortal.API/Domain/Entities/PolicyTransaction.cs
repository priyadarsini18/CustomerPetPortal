using System.ComponentModel.DataAnnotations;

namespace CustomerPetPortal.API.Domain.Entities;

public class PolicyTransaction
{
    public int TransactionId { get; set; }
    public int PolicyId { get; set; }

    [Required, MaxLength(50)]
    public string TransactionType { get; set; } = string.Empty;

    public DateTime EffectiveDate { get; set; }

    [MaxLength(1000)]
    public string Notes { get; set; } = string.Empty;

    public Policy Policy { get; set; } = null!;
}
