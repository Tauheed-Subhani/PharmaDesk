using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using PharmaDesk.Models;
using PharmaDesk.Services;

namespace PharmaDesk.Areas.Identity.Pages.Account;

// Only customers can register. Staff and admins are created by the admin.
public class RegisterModel : PageModel
{
    private readonly SignInManager<IdentityUser> _signInManager;
    private readonly UserManager<IdentityUser> _userManager;
    private readonly ILoginHistoryService _loginHistory;

    public RegisterModel(
        UserManager<IdentityUser> userManager,
        SignInManager<IdentityUser> signInManager,
        ILoginHistoryService loginHistory)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _loginHistory = loginHistory;
    }

    [BindProperty]
    public InputModel Input { get; set; } = default!;

    public string? ReturnUrl { get; set; }

    public class InputModel
    {
        [Required(ErrorMessage = "Enter your email.")]
        [EmailAddress(ErrorMessage = "Enter a valid email address.")]
        [Display(Name = "Email")]
        public string Email { get; set; } = default!;

        [Required(ErrorMessage = "Choose a password.")]
        [StringLength(100, ErrorMessage = "The password must be at least {2} characters long.", MinimumLength = 6)]
        [DataType(DataType.Password)]
        [Display(Name = "Password")]
        public string Password { get; set; } = default!;

        [DataType(DataType.Password)]
        [Display(Name = "Confirm password")]
        [Compare("Password", ErrorMessage = "The two passwords do not match.")]
        public string? ConfirmPassword { get; set; }

        // Must be ticked. Checked on the server in OnPostAsync (never trust the browser alone).
        public bool AcceptPrivacy { get; set; }
    }

    public void OnGet(string? returnUrl = null)
    {
        ReturnUrl = returnUrl;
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

        var user = new IdentityUser { UserName = Input.Email, Email = Input.Email };
        var result = await _userManager.CreateAsync(user, Input.Password);

        if (!result.Succeeded)
        {
            // Show the Identity messages (for example "email already taken")
            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }
            return Page();
        }

        // Every self-registered user is a Customer
        await _userManager.AddToRoleAsync(user, AppRoles.Customer);

        // Registration goes in the login history too
        await _loginHistory.RecordAsync(user.Id, Input.Email, true);

        await _signInManager.SignInAsync(user, isPersistent: false);

        if (returnUrl == Url.Content("~/"))
        {
            return LocalRedirect(RoleHome.GetUrl(new[] { AppRoles.Customer }));
        }

        return LocalRedirect(returnUrl);
    }
}
