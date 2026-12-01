using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using PharmaDesk.Services;

namespace PharmaDesk.Areas.Identity.Pages.Account;

// Step 2 of "forgot password": type the 6-digit code from the email.
public class VerifyOtpModel : PageModel
{
    private readonly IPasswordResetService _passwordResetService;

    public VerifyOtpModel(IPasswordResetService passwordResetService)
    {
        _passwordResetService = passwordResetService;
    }

    [BindProperty]
    public InputModel Input { get; set; } = new();

    public int ValidMinutes => _passwordResetService.OtpValidMinutes;

    public class InputModel
    {
        [Required(ErrorMessage = "Enter your email.")]
        [EmailAddress(ErrorMessage = "Enter a valid email address.")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Enter the 6-digit code.")]
        [Display(Name = "Code")]
        public string Code { get; set; } = string.Empty;
    }

    public void OnGet()
    {
        // The email typed on the previous page (kept in TempData)
        Input.Email = TempData["ResetEmail"] as string ?? string.Empty;
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid)
        {
            return Page();
        }

        var result = await _passwordResetService.VerifyCodeAsync(Input.Email, Input.Code);
        if (!result.Success)
        {
            ModelState.AddModelError(string.Empty, result.Error!);
            Input.Code = string.Empty;
            return Page();
        }

        // The code was right: go on to choose a new password.
        // The one-time reset token is passed in TempData, not in the address bar.
        TempData["ResetEmail"] = Input.Email.Trim();
        TempData["ResetToken"] = result.ResetToken;
        return RedirectToPage("./ResetPassword");
    }
}
