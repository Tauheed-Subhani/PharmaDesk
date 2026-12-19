using Microsoft.AspNetCore.Mvc;
using PharmaDesk.Models;
using PharmaDesk.Services;

namespace PharmaDesk.ViewComponents
{
    // The category bar under the header: "All categories" menu plus one link per category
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
