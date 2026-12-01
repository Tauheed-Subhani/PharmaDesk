using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PharmaDesk.Models;
using PharmaDesk.Services;
using PharmaDesk.ViewModels;

namespace PharmaDesk.Controllers
{
    // All accounts, and creating Pharmacist and PharmacyStaff accounts.
    // (Customers register themselves. Admins are not created here.)
    [Authorize(Roles = AppRoles.Admin)]
    [Route("Admin/Users")]
    public class AdminUsersController : Controller
    {
        private readonly IAdminService _adminService;

        public AdminUsersController(IAdminService adminService)
        {
            _adminService = adminService;
        }

        [HttpGet("")]
        public async Task<IActionResult> Index()
        {
            var users = await _adminService.GetUsersAsync();
            return View(users);
        }

        [HttpGet("Create")]
        public IActionResult Create()
        {
            return View(new CreateInternalUserViewModel());
        }

        [HttpPost("Create")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(CreateInternalUserViewModel form)
        {
            if (!ModelState.IsValid) return View(form);

            var result = await _adminService.CreateInternalUserAsync(form.Email, form.Password, form.Role);
            if (!result.Success)
            {
                ModelState.AddModelError(result.Field, result.Error!);
                return View(form);
            }

            TempData["Success"] = "The " + (form.Role == AppRoles.Pharmacist ? "pharmacist" : "pharmacy staff") +
                                  " account for " + form.Email.Trim() + " was created.";
            return RedirectToAction(nameof(Index));
        }
    }
}
