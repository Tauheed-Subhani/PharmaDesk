using Microsoft.EntityFrameworkCore;
using PharmaDesk.Data;
using PharmaDesk.Models;
using PharmaDesk.Repositories.Interfaces;

namespace PharmaDesk.Repositories;

public class MedicineRepository : Repository<Medicine>, IMedicineRepository
{
    public MedicineRepository(ApplicationDbContext context) : base(context)
    {
    }

    public async Task<List<Medicine>> GetActiveAsync(string? search, int? categoryId)
    {
        var query = _context.Medicines
            .AsNoTracking()
            .Include(m => m.Category)
            .Where(m => m.IsActive);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var text = search.Trim();
            query = query.Where(m => m.Name.Contains(text) || m.Strength.Contains(text));
        }

        if (categoryId.HasValue)
        {
            query = query.Where(m => m.CategoryId == categoryId.Value);
        }

        return await query.OrderBy(m => m.Name).ToListAsync();
    }

    public async Task<Medicine?> GetActiveWithCategoryAsync(int id)
    {
        return await _context.Medicines
            .AsNoTracking()
            .Include(m => m.Category)
            .FirstOrDefaultAsync(m => m.Id == id && m.IsActive);
    }

    public async Task<List<Medicine>> GetActiveForAdminAsync()
    {
        return await _context.Medicines
            .AsNoTracking()
            .Include(m => m.Category)
            .Where(m => m.IsActive)
            .OrderBy(m => m.Name)
            .ToListAsync();
    }
}
