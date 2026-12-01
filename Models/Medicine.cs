using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace PharmaDesk.Models;

public class Medicine
{
    public int Id { get; set; }

    [Required, MaxLength(100)]
    public string Name { get; set; } = string.Empty;

    // For example "500 mg" or "120 ml"
    [Required, MaxLength(50)]
    public string Strength { get; set; } = string.Empty;

    public int CategoryId { get; set; }
    public Category? Category { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal Price { get; set; }

    public int Stock { get; set; }

    public bool RequiresPrescription { get; set; }

    // Relative path such as /images/medicines/abc.jpg. Null when there is no image.
    [MaxLength(300)]
    public string? ImagePath { get; set; }

    // "Removing" a medicine sets this to false. We never delete the row,
    // because old orders point to it.
    public bool IsActive { get; set; } = true;

    // Concurrency token. If two people change the same medicine (for example two orders
    // being sent out that both need it) the second save fails instead of overwriting the first,
    // so stock can never be deducted twice from the same old number.
    [Timestamp]
    public byte[]? RowVersion { get; set; }
}
