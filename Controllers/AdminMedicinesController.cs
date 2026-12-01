using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using PharmaDesk.Models;
using PharmaDesk.Services;
using PharmaDesk.ViewModels;

namespace PharmaDesk.Controllers
{
    // Admin: list, add, edit and remove medicines. Only the Admin role can use it.
    [Authorize(Roles = AppRoles.Admin)]
    [Route("Admin/Medicines")]
    public class AdminMedicinesController : Controller
    {
        private readonly IMedicineService _medicineService;

        public AdminMedicinesController(IMedicineService medicineService)
        {
            _medicineService = medicineService;
        }

        [HttpGet("")]
        public async Task<IActionResult> Index()
        {
            var medicines = await _medicineService.GetForAdminAsync();
            return View(medicines);
        }

        [HttpGet("Create")]
        public async Task<IActionResult> Create()
        {
            var form = new MedicineFormViewModel();
            await FillCategoriesAsync(form);
            return View(form);
        }

        [HttpPost("Create")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(MedicineFormViewModel form)
        {
            if (ModelState.IsValid)
            {
                var result = await _medicineService.CreateAsync(form);
                if (result.Success)
                {
                    TempData["Success"] = form.Name + " was added.";
                    return RedirectToAction(nameof(Index));
                }

                ModelState.AddModelError(result.Field, result.Error!);
            }

            await FillCategoriesAsync(form);
            return View(form);
        }

        [HttpGet("Edit/{id:int}")]
        public async Task<IActionResult> Edit(int id)
        {
            var form = await _medicineService.GetFormForEditAsync(id);
            if (form == null) return NotFound();

            await FillCategoriesAsync(form);
            return View(form);
        }

        [HttpPost("Edit/{id:int}")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, MedicineFormViewModel form)
        {
            // The id in the address is the one we trust
            form.Id = id;

            if (ModelState.IsValid)
            {
                var result = await _medicineService.UpdateAsync(form);
                if (result.Success)
                {
                    TempData["Success"] = form.Name + " was updated.";
                    return RedirectToAction(nameof(Index));
                }

                ModelState.AddModelError(result.Field, result.Error!);
            }

            // Show the picture the medicine really has (not whatever came from the browser)
            var current = await _medicineService.GetFormForEditAsync(id);
            if (current == null) return NotFound();
            form.ExistingImagePath = current.ExistingImagePath;

            await FillCategoriesAsync(form);
            return View(form);
        }

        [HttpPost("Remove/{id:int}")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Remove(int id)
        {
            var removed = await _medicineService.RemoveAsync(id);
            if (removed)
                TempData["Success"] = "The medicine was removed from the shop.";
            else
                TempData["Error"] = "That medicine could not be found.";

            return RedirectToAction(nameof(Index));
        }

        // Fills the category drop-down
        private async Task FillCategoriesAsync(MedicineFormViewModel form)
        {
            var categories = await _medicineService.GetCategoriesAsync();
            form.Categories = categories
                .Select(c => new SelectListItem(c.Name, c.Id.ToString()))
                .ToList();
        }
    }
}
