using PharmaDesk.Models;

namespace PharmaDesk.ViewModels;

// What the bell in the navbar shows
public class NotificationBellViewModel
{
    public int UnreadCount { get; set; }

    // The latest 5, newest first
    public List<Notification> Latest { get; set; } = new();
}
