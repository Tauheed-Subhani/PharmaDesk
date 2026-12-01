using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using PharmaDesk.Models;

namespace PharmaDesk.Hubs;

// Live messages for logged-in users. [Authorize]: a logged-out visitor cannot connect.
// The browser only LISTENS. It cannot call anything on the server through this hub:
// the server pushes messages using IHubContext (see NotificationService).
[Authorize]
public class NotificationHub : Hub
{
    public override async Task OnConnectedAsync()
    {
        // The groups come from the login cookie, never from anything the browser says
        var user = Context.User!;
        var userId = user.FindFirstValue(ClaimTypes.NameIdentifier)!;
        await Groups.AddToGroupAsync(Context.ConnectionId, NotificationGroups.ForUser(userId));

        foreach (var role in AppRoles.All.Where(user.IsInRole))
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, NotificationGroups.ForRole(role));
        }

        await base.OnConnectedAsync();
    }
}
