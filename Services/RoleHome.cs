using System.Security.Claims;
using PharmaDesk.Models;

namespace PharmaDesk.Services;

// Decides which home page a user lands on, based on their role
public static class RoleHome
{
    public static string GetUrl(IEnumerable<string> roles)
    {
        var list = roles.ToList();

        if (list.Contains(AppRoles.Admin)) return "/Admin";
        if (list.Contains(AppRoles.Pharmacist)) return "/Pharmacist";
        if (list.Contains(AppRoles.PharmacyStaff)) return "/Staff";
        if (list.Contains(AppRoles.Customer)) return "/Customer";
        return "/";
    }

    // Same thing, for the user who is currently logged in
    public static string GetUrl(ClaimsPrincipal user)
    {
        var roles = AppRoles.All.Where(user.IsInRole);
        return GetUrl(roles);
    }
}
