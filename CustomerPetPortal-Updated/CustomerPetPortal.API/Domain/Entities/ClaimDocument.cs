using System.ComponentModel.DataAnnotations;

namespace CustomerPetPortal.API.Domain.Entities;

public class ClaimDocument
{
    public int DocumentId { get; set; }
    public int ClaimId { get; set; }

    [Required, MaxLength(255)]
    public string FileName { get; set; } = string.Empty;

    [MaxLength(100)]
    public string DocumentType { get; set; } = "Invoice";

    public DateTime UploadedDate { get; set; } = DateTime.UtcNow;

    public Claim Claim { get; set; } = null!;
}
