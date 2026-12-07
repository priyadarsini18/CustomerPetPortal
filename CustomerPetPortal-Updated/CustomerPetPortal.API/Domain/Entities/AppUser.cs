using System.ComponentModel.DataAnnotations;

namespace CustomerPetPortal.API.Domain.Entities;

public class AppUser
{
    public int AppUserId { get; set; }

    [Required, MaxLength(150)]
    public string UserName { get; set; } = string.Empty;

    [Required]
    public string PasswordHash { get; set; } = string.Empty;

    [Required, MaxLength(50)]
    public string Role { get; set; } = "Customer";
}
