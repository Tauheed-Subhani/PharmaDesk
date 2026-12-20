using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using PharmaDesk.Models;
using PharmaDesk.Services;
using PharmaDesk.ViewModels;

namespace PharmaDesk.Controllers
{
    // All accounts: creating Pharmacist and PharmacyStaff accounts, changing roles,
    // setting passwords and removing accounts. Only the admin can open this.
    // (Customers register themselves. Nobody can be made an admin: there is one admin account.)
    [Authorize(Roles = AppRoles.Admin)]
    [Route("Admin/Users")]
    public class AdminUsersController : Controller
    {
        private readonly IAdminService _adminService;
        private readonly SignInManager<IdentityUser> _signInManager;
        private readonly UserManager<IdentityUser> _userManager;

        public AdminUsersController(
            IAdminService adminService,
            SignInManager<IdentityUser> signInManager,
            UserManager<IdentityUser> userManager)
        {
            _adminService = adminService;
            _signInManager = signInManager;
            _userManager = userManager;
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

        // ----- Manage one account -----

        [HttpGet("Manage/{id}")]
        public async Task<IActionResult> Manage(string id)
        {
            var model = await _adminService.GetUserForManageAsync(id);
            if (model == null) return NotFound();
            return View(model);
        }

        [HttpPost("Manage/{id}/Role")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangeRole(string id, string role)
        {
            var result = await _adminService.ChangeRoleAsync(id, role);
            if (result.Success)
                TempData["Success"] = "The role was changed. The user is signed out and gets the new role when they log in again.";
            else
                TempData["Error"] = result.Error;

            return RedirectToAction(nameof(Manage), new { id });
        }

        [HttpPost("Manage/{id}/Password")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SetPassword(string id, [Bind(Prefix = "Password")] AdminSetPasswordViewModel form)
        {
            var model = await _adminService.GetUserForManageAsync(id);
            if (model == null) return NotFound();

            if (ModelState.IsValid)
            {
                var result = await _adminService.SetPasswordAsync(id, form.NewPassword);
                if (result.Success)
                {
                    // Changing a password signs that user out. If the admin changed their OWN
                    // password, sign them straight back in so they stay on this page.
                    if (id == _userManager.GetUserId(User))
                    {
                        var me = await _userManager.FindByIdAsync(id);
                        if (me != null) await _signInManager.RefreshSignInAsync(me);
                    }

                    TempData["Success"] = "The password was changed. Give the new password to the user.";
                    return RedirectToAction(nameof(Manage), new { id });
                }
                ModelState.AddModelError(result.Field, result.Error!);
            }

            // Show the page again with the errors (the password boxes stay empty)
            model.Password = new AdminSetPasswordViewModel();
            return View(nameof(Manage), model);
        }

        [HttpPost("Manage/{id}/Remove")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Remove(string id)
        {
            var model = await _adminService.GetUserForManageAsync(id);
            var result = await _adminService.RemoveUserAsync(id);
            if (!result.Success)
            {
                TempData["Error"] = result.Error;
                return RedirectToAction(nameof(Manage), new { id });
            }

            TempData["Success"] = (model?.Email ?? "The account") + " was removed and can no longer log in.";
            return RedirectToAction(nameof(Index));
        }
    }
}
