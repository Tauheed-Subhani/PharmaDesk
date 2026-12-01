using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using PharmaDesk.Services;

namespace PharmaDesk.ViewComponents
{
    // The bell in the navbar: the unread count and the latest 5 notifications.
    // Only logged-in users get one.
    public class NotificationBellViewComponent : ViewComponent
    {
        private readonly INotificationService _notificationService;

        public NotificationBellViewComponent(INotificationService notificationService)
        {
            _notificationService = notificationService;
        }

        public async Task<IViewComponentResult> InvokeAsync()
        {
            var userId = UserClaimsPrincipal.FindFirstValue(ClaimTypes.NameIdentifier);
            if (userId == null)
            {
                // A guest has no notifications, so no bell
                return Content(string.Empty);
            }

            var bell = await _notificationService.GetBellAsync(userId);
            return View(bell);
        }
    }
}
