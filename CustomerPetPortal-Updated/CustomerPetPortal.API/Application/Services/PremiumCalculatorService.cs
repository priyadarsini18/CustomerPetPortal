using CustomerPetPortal.API.Application.DTOs;

namespace CustomerPetPortal.API.Application.Services;

public record PremiumCalculationResult(
    decimal BasePremium,
    decimal AgeAdjustment,
    decimal WellnessAmount,
    decimal DiscountAmount,
    decimal FinalPremium,
    decimal AnnualPremium);

public interface IPremiumCalculatorService
{
    PremiumCalculationResult Calculate(
        string species,
        int petAgeYears,
        QuoteCoverageDto coverage,
        string paymentFrequency,
        int activePetCount = 1);
}

public class PremiumCalculatorService : IPremiumCalculatorService
{
    public PremiumCalculationResult Calculate(
        string species,
        int petAgeYears,
        QuoteCoverageDto coverage,
        string paymentFrequency,
        int activePetCount = 1)
    {
        var baseRate = coverage.CoverageType.Trim().ToLowerInvariant() switch
        {
            "accident only" => 25m,
            "accident & illness" => 42m,
            _ => 58m // Comprehensive default
        };

        // Adjust base premium by coverage parameters
        var limitFactor = coverage.AnnualLimit / 10000m;
        var deductibleDiscount = Math.Min(15m, coverage.Deductible / 100m * 2m);
        var reimbursementFactor = coverage.ReimbursementPct / 80m;
        var speciesAdjustment = species.Equals("Dog", StringComparison.OrdinalIgnoreCase) ? 6m : 0m;

        var basePremium = Math.Round(Math.Max(15m, baseRate * limitFactor * reimbursementFactor - deductibleDiscount + speciesAdjustment), 2);

        var ageAdjustment = petAgeYears switch
        {
            <= 3 => 0m,
            <= 7 => 10m,
            <= 11 => 22m,
            _ => 35m
        };

        var wellnessAmount = coverage.Wellness ? 15m : 0m;

        var subTotal = basePremium + ageAdjustment + wellnessAmount;
        decimal discountPct = 0m;
        if (paymentFrequency.Equals("Annual", StringComparison.OrdinalIgnoreCase))
            discountPct += 0.10m;
        if (activePetCount > 1)
            discountPct += 0.05m;

        var discountAmount = Math.Round(subTotal * discountPct, 2);
        var finalMonthly = Math.Round(Math.Max(0m, subTotal - discountAmount), 2);
        var annualPremium = Math.Round(finalMonthly * 12m, 2);

        return new PremiumCalculationResult(
            basePremium,
            ageAdjustment,
            wellnessAmount,
            discountAmount,
            finalMonthly,
            annualPremium);
    }
}
