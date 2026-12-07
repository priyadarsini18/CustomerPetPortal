using System.ComponentModel.DataAnnotations;

namespace CustomerPetPortal.API.Domain.Entities;

public class PolicyCoverage
{
    public int PolicyCoverageId { get; set; }
    public int PolicyId { get; set; }

    [Required, MaxLength(100)]
    public string CoverageType { get; set; } = "Comprehensive";

    public decimal AnnualLimit { get; set; }
    public decimal Deductible { get; set; }
    public decimal ReimbursementPct { get; set; }

    public Policy Policy { get; set; } = null!;
}
