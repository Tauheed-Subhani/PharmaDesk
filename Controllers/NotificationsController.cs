using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PharmaDesk.Services;

namespace PharmaDesk.Controllers
{
    // The bell. Every action only ever touches the notifications of the logged-in user.
    [Authorize]
    public class NotificationsController : Controller
    {
        private readonly INotificationService _notificationService;

        public NotificationsController(INotificationService notificationService)
        {
            _notificationService = notificationService;
        }

        // The id of the logged-in user, read from the login cookie (never from the browser)
        private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

        // The latest 5 as HTML list items. The unread count is sent in a header.
        // jQuery uses this to refresh the bell (for example after the connection comes back).
        [HttpGet]
        public async Task<IActionResult> Latest()
        {
            var bell = await _notificationService.GetBellAsync(UserId);
            Response.Headers["X-Unread-Count"] = bell.UnreadCount.ToString();
            return PartialView("_NotificationItems", bell.Latest);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MarkRead(int id)
        {
            var ok = await _notificationService.MarkReadAsync(UserId, id);
            var unread = await _notificationService.GetUnreadCountAsync(UserId);
            return Json(new { success = ok, unreadCount = unread });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MarkAllRead()
        {
            await _notificationService.MarkAllReadAsync(UserId);
            return Json(new { success = true, unreadCount = 0 });
        }
    }
}
