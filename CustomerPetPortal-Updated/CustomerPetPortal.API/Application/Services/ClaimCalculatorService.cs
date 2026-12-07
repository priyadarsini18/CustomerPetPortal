namespace CustomerPetPortal.API.Application.Services;

public record ClaimCalculationResult(
    decimal EligibleAmount,
    decimal CalculatedApprovedAmount,
    decimal FinalApprovedAmount);

public interface IClaimCalculatorService
{
    ClaimCalculationResult Calculate(
        decimal claimedAmount,
        decimal deductible,
        decimal reimbursementPct,
        decimal remainingAnnualLimit);
}

public class ClaimCalculatorService : IClaimCalculatorService
{
    public ClaimCalculationResult Calculate(
        decimal claimedAmount,
        decimal deductible,
        decimal reimbursementPct,
        decimal remainingAnnualLimit)
    {
        var eligibleAmount = Math.Round(Math.Max(0m, claimedAmount - deductible), 2);
        var calculatedApproved = Math.Round(eligibleAmount * (reimbursementPct / 100m), 2);
        var capped = Math.Min(calculatedApproved, Math.Min(claimedAmount, Math.Max(0m, remainingAnnualLimit)));
        return new ClaimCalculationResult(eligibleAmount, calculatedApproved, Math.Round(capped, 2));
    }
}
