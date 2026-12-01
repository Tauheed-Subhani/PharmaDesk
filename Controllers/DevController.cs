using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PharmaDesk.Models;
using PharmaDesk.Services;

namespace PharmaDesk.Controllers
{
    // Tools for development only. The pages do not exist outside Development.
    [Authorize(Roles = AppRoles.Admin)]
    public class DevController : Controller
    {
        private readonly IWebHostEnvironment _env;
        private readonly IEmailService _emailService;

        public DevController(IWebHostEnvironment env, IEmailService emailService)
        {
            _env = env;
            _emailService = emailService;
        }

        [HttpGet]
        public IActionResult TestEmail()
        {
            if (!_env.IsDevelopment()) return NotFound();
            return View();
        }

        // Crashes on purpose, to check the friendly "Something went wrong" page.
        // It never runs in Production. (In Development you see the developer error page instead;
        // to see the real page run the app with ASPNETCORE_ENVIRONMENT=Staging.)
        [HttpGet]
        public IActionResult Crash()
        {
            if (_env.IsProduction()) return NotFound();
            throw new InvalidOperationException("This crash is a test (Dev/Crash).");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> TestEmail(string toAddress)
        {
            if (!_env.IsDevelopment()) return NotFound();

            if (string.IsNullOrWhiteSpace(toAddress))
            {
                TempData["EmailError"] = "Enter an email address.";
                return RedirectToAction(nameof(TestEmail));
            }

            var sent = await _emailService.SendAsync(
                toAddress,
                "PharmaDesk test email",
                "<p>This is a test email from PharmaDesk. Your email settings work.</p>");

            if (sent)
                TempData["EmailSuccess"] = "Test email sent to " + toAddress + ". Check your dev mailbox.";
            else
                TempData["EmailError"] = "The email could not be sent. Is your dev mailbox (smtp4dev or Papercut) running?";

            return RedirectToAction(nameof(TestEmail));
        }
    }
}
