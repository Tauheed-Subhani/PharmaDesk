using PharmaDesk.Models;

namespace PharmaDesk.Repositories.Interfaces;

public interface IMedicineRepository : IRepository<Medicine>
{
    // Active medicines for the public catalog, with optional search and category filter
    Task<List<Medicine>> GetActiveAsync(string? search, int? categoryId);

    // One active medicine with its category (null if missing or removed)
    Task<Medicine?> GetActiveWithCategoryAsync(int id);

    // Every active medicine, for the admin list
    Task<List<Medicine>> GetActiveForAdminAsync();
}
