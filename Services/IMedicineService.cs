using PharmaDesk.Models;
using PharmaDesk.ViewModels;

namespace PharmaDesk.Services;

public interface IMedicineService
{
    // Public catalog
    Task<List<Medicine>> GetCatalogAsync(string? search, int? categoryId);
    Task<Medicine?> GetActiveByIdAsync(int id);
    Task<List<Category>> GetCategoriesAsync();

    // Admin
    Task<List<Medicine>> GetForAdminAsync();
    Task<MedicineFormViewModel?> GetFormForEditAsync(int id);
    Task<ServiceResult> CreateAsync(MedicineFormViewModel form);
    Task<ServiceResult> UpdateAsync(MedicineFormViewModel form);
    Task<bool> RemoveAsync(int id);
}
