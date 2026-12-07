using System.ComponentModel.DataAnnotations;

namespace CustomerPetPortal.API.Domain.Entities;

public class Address
{
    public int AddressId { get; set; }
    public int CustomerId { get; set; }

    [Required, MaxLength(250)]
    public string Line1 { get; set; } = string.Empty;

    [Required, MaxLength(100)]
    public string City { get; set; } = string.Empty;

    [Required, MaxLength(50)]
    public string State { get; set; } = string.Empty;

    [Required, MaxLength(20)]
    public string ZipCode { get; set; } = string.Empty;

    public bool IsPrimary { get; set; } = true;

    public Customer Customer { get; set; } = null!;
}
