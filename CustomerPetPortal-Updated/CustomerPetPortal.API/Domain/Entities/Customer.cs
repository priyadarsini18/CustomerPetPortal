using System.ComponentModel.DataAnnotations;

namespace CustomerPetPortal.API.Domain.Entities;

public class Customer
{
    public int CustomerId { get; set; }

    [Required, MaxLength(100)]
    public string FirstName { get; set; } = string.Empty;

    [Required, MaxLength(100)]
    public string LastName { get; set; } = string.Empty;

    [Required, MaxLength(255)]
    public string Email { get; set; } = string.Empty;

    [MaxLength(30)]
    public string Phone { get; set; } = string.Empty;

    [MaxLength(20)]
    public string ZipCode { get; set; } = string.Empty;

    [MaxLength(50)]
    public string CommunicationPreference { get; set; } = "Email";

    public bool IsActive { get; set; } = true;

    [MaxLength(250)]
    public string AddressLine1 { get; set; } = string.Empty;

    [MaxLength(100)]
    public string City { get; set; } = string.Empty;

    [MaxLength(50)]
    public string State { get; set; } = string.Empty;

    public ICollection<Pet> Pets { get; set; } = new List<Pet>();
    public ICollection<Quote> Quotes { get; set; } = new List<Quote>();
    public ICollection<Policy> Policies { get; set; } = new List<Policy>();
}
