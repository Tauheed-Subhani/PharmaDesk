using Microsoft.AspNetCore.Mvc;
using PharmaDesk.Models;
using PharmaDesk.Services;

namespace PharmaDesk.ViewComponents
{
    // The "Medicines" drop-down in the navbar, listing every category
    public class CategoryMenuViewComponent : ViewComponent
    {
        private readonly IMedicineService _medicineService;

        public CategoryMenuViewComponent(IMedicineService medicineService)
        {
            _medicineService = medicineService;
        }

        public async Task<IViewComponentResult> InvokeAsync()
        {
            // The pharmacist and staff never browse medicines
            if (UserClaimsPrincipal.IsInRole(AppRoles.Pharmacist) || UserClaimsPrincipal.IsInRole(AppRoles.PharmacyStaff))
            {
                return Content(string.Empty);
            }

            var categories = await _medicineService.GetCategoriesAsync();
            return View(categories);
        }
    }
}
