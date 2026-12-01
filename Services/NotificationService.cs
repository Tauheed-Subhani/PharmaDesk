using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.SignalR;
using PharmaDesk.Hubs;
using PharmaDesk.Models;
using PharmaDesk.Repositories.Interfaces;
using PharmaDesk.ViewModels;

namespace PharmaDesk.Services;

// In-app notifications. The rule: SAVE first, then push.
// Saved first means a user who is offline still finds the notification when they log in.
// Pushing is only a bonus for users who have a page open right now.
public class NotificationService : INotificationService
{
    private readonly INotificationRepository _notifications;
    private readonly IHubContext<NotificationHub> _hub;
    private readonly UserManager<IdentityUser> _users;
    private readonly ILogger<NotificationService> _logger;

    public NotificationService(
        INotificationRepository notifications,
        IHubContext<NotificationHub> hub,
        UserManager<IdentityUser> users,
        ILogger<NotificationService> logger)
    {
        _notifications = notifications;
        _hub = hub;
        _users = users;
        _logger = logger;
    }

    public async Task NotifyUserAsync(string userId, string message, string? link)
    {
        // 1. Save it
        var notification = NewNotification(userId, message, link);
        await _notifications.AddAsync(notification);
        await _notifications.SaveAsync();

        // 2. Then push it
        await PushAsync(notification);
    }

    public async Task NotifyRoleAsync(string role, string message, string? link)
    {
        var usersInRole = await _users.GetUsersInRoleAsync(role);

        // 1. Save one notification for each user (one save for all of them)
        var created = new List<Notification>();
        foreach (var user in usersInRole)
        {
            var notification = NewNotification(user.Id, message, link);
            await _notifications.AddAsync(notification);
            created.Add(notification);
        }
        await _notifications.SaveAsync();

        // 2. Then push each one to its own user
        foreach (var notification in created)
        {
            await PushAsync(notification);
        }
    }

    public async Task NotifyQueueChangedAsync(string role)
    {
        try
        {
            await _hub.Clients.Group(NotificationGroups.ForRole(role)).SendAsync("queueChanged");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Could not push the queue change to role {Role}", role);
        }
    }

    // ---------- The bell ----------

    public async Task<NotificationBellViewModel> GetBellAsync(string userId)
    {
        return new NotificationBellViewModel
        {
            UnreadCount = await _notifications.CountUnreadAsync(userId),
            Latest = await _notifications.GetLatestForUserAsync(userId, 5)
        };
    }

    public async Task<bool> MarkReadAsync(string userId, int notificationId)
    {
        var notification = await _notifications.GetByIdAsync(notificationId);

        // Someone else's notification looks the same as a missing one
        if (notification == null || notification.UserId != userId) return false;

        if (!notification.IsRead)
        {
            notification.IsRead = true;
            await _notifications.SaveAsync();
        }
        return true;
    }

    public async Task MarkAllReadAsync(string userId)
    {
        var unread = await _notifications.GetUnreadForUserAsync(userId);
        foreach (var notification in unread)
        {
            notification.IsRead = true;
        }
        await _notifications.SaveAsync();
    }

    public Task<int> GetUnreadCountAsync(string userId)
    {
        return _notifications.CountUnreadAsync(userId);
    }

    // ---------- Helpers ----------

    private static Notification NewNotification(string userId, string message, string? link)
    {
        return new Notification
        {
            UserId = userId,
            Message = message.Length > 300 ? message.Substring(0, 300) : message,
            Link = link,
            IsRead = false,
            CreatedAt = DateTime.UtcNow
        };
    }

    // Sends a SMALL message: the id, the text, the link and the new unread count. Never a whole page.
    private async Task PushAsync(Notification notification)
    {
        try
        {
            var unread = await _notifications.CountUnreadAsync(notification.UserId);

            await _hub.Clients
                .Group(NotificationGroups.ForUser(notification.UserId))
                .SendAsync("notificationReceived", new
                {
                    id = notification.Id,
                    message = notification.Message,
                    link = notification.Link,
                    unreadCount = unread
                });
        }
        catch (Exception ex)
        {
            // The notification is already saved, so nothing is lost if the push fails
            _logger.LogError(ex, "Could not push notification {NotificationId}", notification.Id);
        }
    }
}
