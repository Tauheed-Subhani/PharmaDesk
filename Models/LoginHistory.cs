using System.ComponentModel.DataAnnotations;

namespace PharmaDesk.Models;

// One row for every login attempt (success and failure) and every registration
public class LoginHistory
{
    public int Id { get; set; }

    // Null when the email does not belong to any user
    public string? UserId { get; set; }

    [Required, MaxLength(256)]
    public string Email { get; set; } = string.Empty;

    public DateTime Time { get; set; } = DateTime.UtcNow;

    public bool Success { get; set; }

    [MaxLength(64)]
    public string? IpAddress { get; set; }

    [MaxLength(512)]
    public string? UserAgent { get; set; }
}
