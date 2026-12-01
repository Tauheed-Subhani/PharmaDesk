using System.ComponentModel.DataAnnotations;

namespace PharmaDesk.Models;

// One 6-digit code sent to a user who forgot their password.
// The code itself is NEVER stored: only a salted hash of it.
public class PasswordResetOtp
{
    public int Id { get; set; }

    [Required]
    public string UserId { get; set; } = string.Empty;

    // "salt.hash" in base64. Never the plain 6-digit code.
    [Required, MaxLength(200)]
    public string OtpHash { get; set; } = string.Empty;

    public DateTime ExpiresAt { get; set; }

    // How many wrong codes were typed. At the limit the code is locked.
    public int Attempts { get; set; }

    // Set when the code was used, or cancelled because a newer code was sent. Null = still usable.
    public DateTime? UsedAt { get; set; }
}
