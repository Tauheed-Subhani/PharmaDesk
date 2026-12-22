using Microsoft.AspNetCore.Mvc;
using PharmaDesk.Services;
using PharmaDesk.ViewModels;

namespace PharmaDesk.ViewComponents
{
    // The category tiles with a picture and the number of medicines (home page and Medicines page)
    public class CategoryMenuViewComponent : ViewComponent
    {
        private readonly IMedicineService _medicineService;

        public CategoryMenuViewComponent(IMedicineService medicineService)
        {
            _medicineService = medicineService;
        }

        // selectedId = the category that is filtering the medicines now (null = all)
        public async Task<IViewComponentResult> InvokeAsync(int? selectedId)
        {
            var model = new CatalogViewModel
            {
                CategoryId = selectedId,
                Categories = await _medicineService.GetCategoriesAsync(),
                // All medicines, so the number on each tile is right even while a filter is on
                Medicines = await _medicineService.GetCatalogAsync(null, null)
            };
            return View(model);
        }
    }
}
