using System.ComponentModel.DataAnnotations;

namespace PharmaDesk.Models;

// A message for one user, shown in their bell. It is saved in the database FIRST,
// so a user who is offline still sees it the next time they log in.
public class Notification
{
    public int Id { get; set; }

    [Required]
    public string UserId { get; set; } = string.Empty;

    [Required, MaxLength(300)]
    public string Message { get; set; } = string.Empty;

    // The page to open when the notification is clicked (a path on this site, or empty)
    [MaxLength(200)]
    public string? Link { get; set; }

    public bool IsRead { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
