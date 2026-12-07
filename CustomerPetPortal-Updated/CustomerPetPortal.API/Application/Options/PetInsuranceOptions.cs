namespace CustomerPetPortal.API.Application.Options;

public class PetInsuranceOptions
{
    public const string SectionName = "PetInsuranceRules";
    public int MaxPetAgeYears { get; set; } = 15;
    public int QuoteExpiryDays { get; set; } = 30;
    public int RenewalWindowDays { get; set; } = 30;
}
