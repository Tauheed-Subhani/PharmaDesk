using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using PharmaDesk.Services;

namespace PharmaDesk.Areas.Identity.Pages.Account;

// Step 1 of "forgot password": enter your email, we send a 6-digit code.
public class ForgotPasswordModel : PageModel
{
    private readonly IPasswordResetService _passwordResetService;

    public ForgotPasswordModel(IPasswordResetService passwordResetService)
    {
        _passwordResetService = passwordResetService;
    }

    [BindProperty]
    public InputModel Input { get; set; } = default!;

    public class InputModel
    {
        [Required(ErrorMessage = "Enter your email.")]
        [EmailAddress(ErrorMessage = "Enter a valid email address.")]
        public string Email { get; set; } = default!;
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid)
        {
            return Page();
        }

        var result = await _passwordResetService.RequestCodeAsync(Input.Email);

        // Only fails when this email asked less than a minute ago
        if (!result.Success)
        {
            ModelState.AddModelError(string.Empty, result.Error!);
            return Page();
        }

        // The SAME next page whether the account exists or not.
        // The email travels in TempData, not in the address bar.
        TempData["ResetEmail"] = Input.Email.Trim();
        return RedirectToPage("./VerifyOtp");
    }
}
