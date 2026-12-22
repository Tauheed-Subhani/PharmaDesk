using Microsoft.EntityFrameworkCore;
using PharmaDesk.Data;
using PharmaDesk.Models;
using PharmaDesk.Repositories.Interfaces;

namespace PharmaDesk.Repositories;

public class OrderRepository : Repository<Order>, IOrderRepository
{
    public OrderRepository(ApplicationDbContext context) : base(context)
    {
    }

    public async Task<Order?> GetWithItemsAsync(int id)
    {
        return await _context.Orders
            .AsNoTracking()
            .Include(o => o.Items)
                .ThenInclude(i => i.Medicine)
            .FirstOrDefaultAsync(o => o.Id == id);
    }

    public async Task<Order?> GetForUpdateWithItemsAsync(int id)
    {
        // No AsNoTracking: EF watches these objects, so changes to the order
        // and to each medicine's stock are saved together in one transaction.
        return await _context.Orders
            .Include(o => o.Items)
                .ThenInclude(i => i.Medicine)
            .FirstOrDefaultAsync(o => o.Id == id);
    }

    public async Task<List<Order>> GetByStatusAsync(string status)
    {
        return await _context.Orders
            .AsNoTracking()
            .Include(o => o.Items)
            .Where(o => o.Status == status)
            .OrderBy(o => o.CreatedAt)
            .ToListAsync();
    }

    public async Task<List<Order>> GetForCustomerAsync(string userId)
    {
        return await _context.Orders
            .AsNoTracking()
            .Include(o => o.Items)
            .Where(o => o.UserId == userId)
            .OrderByDescending(o => o.CreatedAt)
            .ToListAsync();
    }

    public async Task<List<Order>> GetLatestAsync(int count)
    {
        return await _context.Orders
            .AsNoTracking()
            .Include(o => o.Items)
            .OrderByDescending(o => o.CreatedAt)
            .ThenByDescending(o => o.Id)
            .Take(count)
            .ToListAsync();
    }

    public async Task<List<Order>> SearchAsync(string? status, string? search, DateTime? fromUtc, DateTime? toUtcExclusive)
    {
        var query = _context.Orders.AsNoTracking().Include(o => o.Items).AsQueryable();

        if (!string.IsNullOrEmpty(status))
            query = query.Where(o => o.Status == status);
        if (!string.IsNullOrWhiteSpace(search))
        {
            // "12" or "#12" finds order number 12. Any other text looks in the customer's name.
            var text = search.Trim().TrimStart('#');
            if (int.TryParse(text, out var orderId))
                query = query.Where(o => o.Id == orderId);
            else
                query = query.Where(o => o.ShipFullName.Contains(text));
        }
        if (fromUtc.HasValue)
            query = query.Where(o => o.CreatedAt >= fromUtc.Value);
        if (toUtcExclusive.HasValue)
            query = query.Where(o => o.CreatedAt < toUtcExclusive.Value);

        return await query.OrderByDescending(o => o.CreatedAt).ThenByDescending(o => o.Id).ToListAsync();
    }

    public async Task<int> CountByStatusAsync(string status)
    {
        return await _context.Orders.CountAsync(o => o.Status == status);
    }
}
