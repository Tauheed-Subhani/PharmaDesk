using PharmaDesk.Models;

namespace PharmaDesk.Repositories.Interfaces;

public interface INotificationRepository : IRepository<Notification>
{
    // The newest notifications of ONE user (read-only)
    Task<List<Notification>> GetLatestForUserAsync(string userId, int take);

    Task<int> CountUnreadAsync(string userId);

    // This user's unread notifications. TRACKED, so they can be marked as read and saved.
    Task<List<Notification>> GetUnreadForUserAsync(string userId);
}
