using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using PharmaDesk.Services;

namespace PharmaDesk.Areas.Identity.Pages.Account;

public class LoginModel : PageModel
{
    private readonly SignInManager<IdentityUser> _signInManager;
    private readonly UserManager<IdentityUser> _userManager;
    private readonly ILoginHistoryService _loginHistory;

    public LoginModel(
        SignInManager<IdentityUser> signInManager,
        UserManager<IdentityUser> userManager,
        ILoginHistoryService loginHistory)
    {
        _signInManager = signInManager;
        _userManager = userManager;
        _loginHistory = loginHistory;
    }

    [BindProperty]
    public InputModel Input { get; set; } = default!;

    public string? ReturnUrl { get; set; }

    public class InputModel
    {
        [Required(ErrorMessage = "Enter your email.")]
        [EmailAddress(ErrorMessage = "Enter a valid email address.")]
        public string Email { get; set; } = default!;

        [Required(ErrorMessage = "Enter your password.")]
        [DataType(DataType.Password)]
        public string Password { get; set; } = default!;

        [Display(Name = "Remember me")]
        public bool RememberMe { get; set; }

        // Must be ticked. Checked on the server in OnPostAsync (never trust the browser alone).
        public bool AcceptPrivacy { get; set; }
    }

    public async Task OnGetAsync(string? returnUrl = null)
    {
        // Clear any old external cookie so the login starts clean
        await HttpContext.SignOutAsync(IdentityConstants.ExternalScheme);
        ReturnUrl = returnUrl ?? Url.Content("~/");
    }

    public async Task<IActionResult> OnPostAsync(string? returnUrl = null)
    {
        returnUrl ??= Url.Content("~/");
        ReturnUrl = returnUrl;

        // The privacy policy box must be ticked
        if (!Input.AcceptPrivacy)
        {
            ModelState.AddModelError("Input.AcceptPrivacy", "Please tick the box to agree to the privacy policy.");
        }

        if (!ModelState.IsValid)
        {
            return Page();
        }

        // Find the user first, so the history row can store the user id
        var user = await _userManager.FindByEmailAsync(Input.Email);

        var result = await _signInManager.PasswordSignInAsync(
            Input.Email, Input.Password, Input.RememberMe, lockoutOnFailure: false);

        // Record EVERY attempt, success or failure
        await _loginHistory.RecordAsync(user?.Id, Input.Email, result.Succeeded);

        if (!result.Succeeded || user == null)
        {
            ModelState.AddModelError(string.Empty, "Email or password is incorrect.");
            return Page();
        }

        // If the user was sent here from a protected page, go back there.
        // Otherwise go to the home page for their role.
        if (returnUrl == Url.Content("~/"))
        {
            var roles = await _userManager.GetRolesAsync(user);
            return LocalRedirect(RoleHome.GetUrl(roles));
        }

        return LocalRedirect(returnUrl);
    }
}
