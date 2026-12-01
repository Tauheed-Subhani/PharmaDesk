using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PharmaDesk.Models;
using PharmaDesk.Services;
using PharmaDesk.ViewModels;

namespace PharmaDesk.Controllers
{
    // The customer's address book. A customer only ever sees their own addresses.
    [Authorize(Roles = AppRoles.Customer)]
    public class AddressesController : Controller
    {
        private readonly IAddressService _addressService;

        public AddressesController(IAddressService addressService)
        {
            _addressService = addressService;
        }

        // The id of the logged-in user, read from the login cookie (never from the browser's form)
        private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

        public async Task<IActionResult> Index()
        {
            var addresses = await _addressService.GetForUserAsync(UserId);
            return View(addresses);
        }

        [HttpGet]
        public IActionResult Create(string? returnUrl = null)
        {
            return View(new AddressFormViewModel { ReturnUrl = returnUrl });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(AddressFormViewModel form)
        {
            if (!ModelState.IsValid) return View(form);

            await _addressService.CreateAsync(UserId, form);
            TempData["Success"] = "Address saved.";
            return RedirectAfterSave(form.ReturnUrl);
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id, string? returnUrl = null)
        {
            var form = await _addressService.GetFormAsync(id, UserId);
            if (form == null) return NotFound();

            form.ReturnUrl = returnUrl;
            return View(form);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, AddressFormViewModel form)
        {
            // The id in the address is the one we trust
            form.Id = id;
            if (!ModelState.IsValid) return View(form);

            var updated = await _addressService.UpdateAsync(UserId, form);
            if (!updated) return NotFound();

            TempData["Success"] = "Address updated.";
            return RedirectAfterSave(form.ReturnUrl);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var deleted = await _addressService.DeleteAsync(UserId, id);
            if (deleted)
                TempData["Success"] = "Address deleted.";
            else
                TempData["Error"] = "That address could not be found.";

            return RedirectToAction(nameof(Index));
        }

        // Go back to where the customer came from (only to a page on this site)
        private IActionResult RedirectAfterSave(string? returnUrl)
        {
            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            {
                return LocalRedirect(returnUrl);
            }
            return RedirectToAction(nameof(Index));
        }
    }
}
