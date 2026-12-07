using System.ComponentModel.DataAnnotations;

namespace CustomerPetPortal.API.Domain.Entities;

public static class PolicyStatuses
{
    public const string Pending = "Pending";
    public const string Active = "Active";
    public const string ExpiringSoon = "Expiring Soon";
    public const string Expired = "Expired";
    public const string Cancelled = "Cancelled";
    public const string Inactive = "Inactive";
}

public class Policy
{
    public int PolicyId { get; set; }

    public string? PolicyNumber { get; set; }

    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }

    [Required, MaxLength(30)]
    public string Status { get; set; } = PolicyStatuses.Active;

    public int? CustomerId { get; set; }
    public int? PetId { get; set; }
    public int? QuoteId { get; set; }

    public string QuoteNumber { get; set; } = string.Empty;
    public string CustomerRef { get; set; } = string.Empty;
    public string CustomerName { get; set; } = string.Empty;
    public string CustomerEmail { get; set; } = string.Empty;
    public string CustomerPhone { get; set; } = string.Empty;
    public string PetRef { get; set; } = string.Empty;

    [MaxLength(30)]
    public string PaymentFrequency { get; set; } = "Annual";

    public decimal Premium { get; set; }
    public int Age { get; set; }
    public string PetName { get; set; } = string.Empty;
    public string PetType { get; set; } = string.Empty;
    public string Breed { get; set; } = string.Empty;

    public string? Coverage { get; set; }
    public decimal? AnnualLimit { get; set; }
    public decimal? Deductible { get; set; }
    public decimal? ReimbursementPercentage { get; set; }

    public Quote? Quote { get; set; }
    public Customer? Customer { get; set; }
    public Pet? Pet { get; set; }
    public ICollection<PolicyCoverage> Coverages { get; set; } = new List<PolicyCoverage>();
    public ICollection<PolicyRenewal> Renewals { get; set; } = new List<PolicyRenewal>();
    public ICollection<PolicyTransaction> Transactions { get; set; } = new List<PolicyTransaction>();
    public ICollection<Claim> Claims { get; set; } = new List<Claim>();
}
