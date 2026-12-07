using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CustomerPetPortal.API.Domain.Entities;

public class Pet
{
    public int PetId { get; set; }
    public int CustomerId { get; set; }

    [Required, MaxLength(100)]
    public string PetName { get; set; } = string.Empty;

    [Required, MaxLength(50)]
    public string Species { get; set; } = string.Empty;

    [MaxLength(100)]
    public string Breed { get; set; } = string.Empty;

    public DateTime DateOfBirth { get; set; }

    [MaxLength(20)]
    public string Gender { get; set; } = "Unknown";

    public bool HasPreExistingCondition { get; set; }

    public bool IsActive { get; set; } = true;

    public decimal Weight { get; set; }

    [MaxLength(50)]
    public string VaccinationStatus { get; set; } = "Unknown";

    [MaxLength(100)]
    public string MicrochipNumber { get; set; } = string.Empty;

    [MaxLength(50)]
    public string Color { get; set; } = "Unknown";

    [NotMapped]
    public int AgeInYears
    {
        get
        {
            var today = DateTime.UtcNow.Date;
            var age = today.Year - DateOfBirth.Date.Year;
            if (DateOfBirth.Date > today.AddYears(-age)) age--;
            return Math.Max(0, age);
        }
    }

    public Customer Customer { get; set; } = null!;
    public ICollection<Quote> Quotes { get; set; } = new List<Quote>();
    public ICollection<Policy> Policies { get; set; } = new List<Policy>();
}
