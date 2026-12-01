using Microsoft.AspNetCore.Mvc;
using PharmaDesk.Services;
using PharmaDesk.ViewModels;

namespace PharmaDesk.Controllers
{
    // Public medicine catalog. Open to guests.
    public class CatalogController : Controller
    {
        private readonly IMedicineService _medicineService;

        public CatalogController(IMedicineService medicineService)
        {
            _medicineService = medicineService;
        }

        // The full page
        public async Task<IActionResult> Index(string? q, int? categoryId)
        {
            var model = new CatalogViewModel
            {
                Search = q,
                CategoryId = categoryId,
                Categories = await _medicineService.GetCategoriesAsync(),
                Medicines = await _medicineService.GetCatalogAsync(q, categoryId)
            };
            return View(model);
        }

        // Called by jQuery (AJAX): returns only the grid of cards
        public async Task<IActionResult> Search(string? q, int? categoryId)
        {
            var medicines = await _medicineService.GetCatalogAsync(q, categoryId);
            return PartialView("_MedicineGrid", medicines);
        }

        public async Task<IActionResult> Details(int id)
        {
            // Removed medicines are not found
            var medicine = await _medicineService.GetActiveByIdAsync(id);
            if (medicine == null) return NotFound();

            return View(medicine);
        }
    }
}
