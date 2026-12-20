using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.RazorPages;
using PharmaDesk.Models;

namespace PharmaDesk.Areas.Identity.Pages.Account;

// Forgot password: the app sends no emails, so this page shows the admin's email address.
// The user asks the admin, the admin sets a new password on Admin -> Users -> Manage
// and gives it to the user outside the app.
public class ForgotPasswordModel : PageModel
{
    private readonly UserManager<IdentityUser> _userManager;

    public ForgotPasswordModel(UserManager<IdentityUser> userManager)
    {
        _userManager = userManager;
    }

    // The admin's email, read from the database (there is exactly one admin account)
    public string? AdminEmail { get; private set; }

    public async Task OnGetAsync()
    {
        var admins = await _userManager.GetUsersInRoleAsync(AppRoles.Admin);
        AdminEmail = admins.FirstOrDefault()?.Email;
    }
}
