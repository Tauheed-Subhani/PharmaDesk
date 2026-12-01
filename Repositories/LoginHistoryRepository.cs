using Microsoft.EntityFrameworkCore;
using PharmaDesk.Data;
using PharmaDesk.Models;
using PharmaDesk.Repositories.Interfaces;

namespace PharmaDesk.Repositories;

public class LoginHistoryRepository : Repository<LoginHistory>, ILoginHistoryRepository
{
    public LoginHistoryRepository(ApplicationDbContext context) : base(context)
    {
    }

    public async Task<(List<LoginHistory> Items, int Total)> SearchAsync(
        string? emailContains, bool? success, DateTime? fromUtc, DateTime? toUtcExclusive, int skip, int take)
    {
        var query = _context.LoginHistories.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(emailContains))
        {
            var text = emailContains.Trim();
            query = query.Where(l => l.Email.Contains(text));
        }
        if (success.HasValue)
            query = query.Where(l => l.Success == success.Value);
        if (fromUtc.HasValue)
            query = query.Where(l => l.Time >= fromUtc.Value);
        if (toUtcExclusive.HasValue)
            query = query.Where(l => l.Time < toUtcExclusive.Value);

        var total = await query.CountAsync();

        // Newest first. The Id breaks ties so paging never skips or repeats a row.
        var items = await query
            .OrderByDescending(l => l.Time)
            .ThenByDescending(l => l.Id)
            .Skip(skip)
            .Take(take)
            .ToListAsync();

        return (items, total);
    }
}
