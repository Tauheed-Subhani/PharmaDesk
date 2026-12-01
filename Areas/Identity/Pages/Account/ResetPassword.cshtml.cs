using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace PharmaDesk.Areas.Identity.Pages.Account;

// Step 3 of "forgot password": choose a new password.
// You only get here after typing a correct code (VerifyOtp).
public class ResetPasswordModel : PageModel
{
    private readonly UserManager<IdentityUser> _userManager;

    public ResetPasswordModel(UserManager<IdentityUser> userManager)
    {
        _userManager = userManager;
    }

    [BindProperty]
    public InputModel Input { get; set; } = new();

    public class InputModel
    {
        [Required]
        [EmailAddress]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Choose a new password.")]
        [DataType(DataType.Password)]
        [Display(Name = "New password")]
        public string Password { get; set; } = string.Empty;

        [DataType(DataType.Password)]
        [Display(Name = "Confirm new password")]
        [Compare("Password", ErrorMessage = "The two passwords do not match.")]
        public string? ConfirmPassword { get; set; }

        // The one-time Identity reset token from VerifyOtp
        [Required]
        public string Code { get; set; } = string.Empty;
    }

    public IActionResult OnGet()
    {
        var email = TempData["ResetEmail"] as string;
        var token = TempData["ResetToken"] as string;

        // Nobody can open this page without a correct code
        if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(token))
        {
            return RedirectToPage("./ForgotPassword");
        }

        Input = new InputModel { Email = email, Code = token };
        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid)
        {
            return Page();
        }

        var user = await _userManager.FindByEmailAsync(Input.Email);
        if (user == null)
        {
            // Do not reveal that the user does not exist
            return RedirectToPage("./ResetPasswordConfirmation");
        }

        // Identity checks the token and the normal password rules
        var result = await _userManager.ResetPasswordAsync(user, Input.Code, Input.Password);
        if (result.Succeeded)
        {
            return RedirectToPage("./ResetPasswordConfirmation");
        }

        // For example "Passwords must have at least one digit". The page is shown again, token kept.
        foreach (var error in result.Errors)
        {
            ModelState.AddModelError(string.Empty, error.Description);
        }
        return Page();
    }
}
