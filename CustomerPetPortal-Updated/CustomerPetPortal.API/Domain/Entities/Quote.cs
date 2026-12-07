using System.ComponentModel.DataAnnotations;

namespace CustomerPetPortal.API.Domain.Entities;

public enum QuoteStatus
{
    Draft = 0,
    Active = 1,
    Approved = 2,
    Converted = 3,
    Expired = 4,
    Cancelled = 5
}

public class Quote
{
    public int QuoteId { get; set; }

    [Required, MaxLength(50)]
    public string QuoteNumber { get; set; } = string.Empty;

    public int CustomerId { get; set; }
    public int PetId { get; set; }

    public DateTime CreatedDate { get; set; } = DateTime.UtcNow;
    public DateTime ExpiryDate { get; set; } = DateTime.UtcNow.AddDays(30);

    public QuoteStatus Status { get; set; } = QuoteStatus.Active;

    public decimal BasePremium { get; set; }
    public decimal AgeAdjustment { get; set; }
    public decimal WellnessAmount { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal FinalPremium { get; set; }

    public string CustomerName { get; set; } = string.Empty;
    public string CustomerEmail { get; set; } = string.Empty;
    public string CustomerPhone { get; set; } = string.Empty;
    public string PetName { get; set; } = string.Empty;
    public string PetType { get; set; } = string.Empty;
    public string Breed { get; set; } = string.Empty;
    public int Age { get; set; }

    public decimal AnnualPremium { get; set; }

    [MaxLength(30)]
    public string PaymentFrequency { get; set; } = "Monthly";

    public string CoverageType { get; set; } = "Comprehensive";
    public decimal AnnualLimit { get; set; }
    public decimal Deductible { get; set; }
    public decimal ReimbursementPct { get; set; }

    public Customer Customer { get; set; } = null!;
    public Pet Pet { get; set; } = null!;
    public QuoteCoverage? Coverage { get; set; }
    public Policy? Policy { get; set; }
}
