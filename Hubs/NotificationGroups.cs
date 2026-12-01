using PharmaDesk.Models;

namespace PharmaDesk.Hubs;

// The only place the SignalR group names are built
public static class NotificationGroups
{
    // One group per user: for messages meant for exactly one person
    public static string ForUser(string userId) => "user-" + userId;

    // One group per role: for "something changed in your queue" pings
    public static string ForRole(string role) => "role-" + role;
}
