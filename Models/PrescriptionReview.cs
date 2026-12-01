using System.ComponentModel.DataAnnotations;

namespace PharmaDesk.Models;

// One decision by a pharmacist on one order. There is at most one per order.
public class PrescriptionReview
{
    public int Id { get; set; }

    public int OrderId { get; set; }
    public Order? Order { get; set; }

    // The pharmacist who decided (an Identity user id)
    [Required]
    public string PharmacistId { get; set; } = string.Empty;

    // One of the ReviewDecision constants
    [Required, MaxLength(20)]
    public string Decision { get; set; } = string.Empty;

    // One of the RejectionReasons (only when rejected)
    [MaxLength(100)]
    public string? ReasonCategory { get; set; }

    // Free text, required when the reason is "Other"
    [MaxLength(500)]
    public string? ReasonNote { get; set; }

    public DateTime DecidedAt { get; set; } = DateTime.UtcNow;
}
