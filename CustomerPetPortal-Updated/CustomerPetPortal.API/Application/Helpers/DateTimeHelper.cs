namespace CustomerPetPortal.API.Application.Helpers;

public static class DateTimeHelper
{
    public static DateTime EnsureUtc(DateTime value) =>
        value.Kind switch
        {
            DateTimeKind.Utc => value,
            DateTimeKind.Local => value.ToUniversalTime(),
            _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
        };

    public static DateTime? EnsureUtc(DateTime? value) =>
        value.HasValue ? EnsureUtc(value.Value) : null;

    public static int CalculateAgeInYears(DateTime dateOfBirth, DateTime? asOf = null)
    {
        var referenceDate = (asOf ?? DateTime.UtcNow).Date;
        var dob = dateOfBirth.Date;
        if (dob > referenceDate) return -1;

        var age = referenceDate.Year - dob.Year;
        if (dob > referenceDate.AddYears(-age)) age--;
        return age;
    }

    public static string GenerateCode(string prefix) =>
        $"{prefix}-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}";
}
