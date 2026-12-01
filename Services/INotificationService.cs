using PharmaDesk.ViewModels;

namespace PharmaDesk.Services;

public interface INotificationService
{
    // Saves a notification for ONE user, THEN pushes it live to that user's open pages.
    Task NotifyUserAsync(string userId, string message, string? link);

    // The same for EVERY user in a role (each gets their own saved notification).
    Task NotifyRoleAsync(string role, string message, string? link);

    // A small "your queue changed, refresh it" ping for everyone in a role. Nothing is saved.
    Task NotifyQueueChangedAsync(string role);

    // For the bell
    Task<NotificationBellViewModel> GetBellAsync(string userId);

    // Marks one notification as read. Only the owner can do it. False if it is not theirs.
    Task<bool> MarkReadAsync(string userId, int notificationId);

    Task MarkAllReadAsync(string userId);

    Task<int> GetUnreadCountAsync(string userId);
}
