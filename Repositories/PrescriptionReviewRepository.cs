using Microsoft.EntityFrameworkCore;
using PharmaDesk.Data;
using PharmaDesk.Models;
using PharmaDesk.Repositories.Interfaces;

namespace PharmaDesk.Repositories;

public class PrescriptionReviewRepository : Repository<PrescriptionReview>, IPrescriptionReviewRepository
{
    public PrescriptionReviewRepository(ApplicationDbContext context) : base(context)
    {
    }

    public async Task<List<PrescriptionReview>> SearchAsync(
        string? decision, string? reasonCategory, DateTime? fromUtc, DateTime? toUtcExclusive)
    {
        var query = _context.PrescriptionReviews.AsNoTracking().Include(r => r.Order).AsQueryable();

        if (!string.IsNullOrEmpty(decision))
            query = query.Where(r => r.Decision == decision);
        if (!string.IsNullOrEmpty(reasonCategory))
            query = query.Where(r => r.ReasonCategory == reasonCategory);
        if (fromUtc.HasValue)
            query = query.Where(r => r.DecidedAt >= fromUtc.Value);
        if (toUtcExclusive.HasValue)
            query = query.Where(r => r.DecidedAt < toUtcExclusive.Value);

        return await query.OrderByDescending(r => r.DecidedAt).ThenByDescending(r => r.Id).ToListAsync();
    }

    public async Task<Dictionary<string, int>> CountRejectionsByReasonAsync(DateTime? fromUtc, DateTime? toUtcExclusive)
    {
        var query = _context.PrescriptionReviews
            .AsNoTracking()
            .Where(r => r.Decision == ReviewDecision.Rejected && r.ReasonCategory != null);

        if (fromUtc.HasValue)
            query = query.Where(r => r.DecidedAt >= fromUtc.Value);
        if (toUtcExclusive.HasValue)
            query = query.Where(r => r.DecidedAt < toUtcExclusive.Value);

        return await query
            .GroupBy(r => r.ReasonCategory!)
            .Select(g => new { Reason = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.Reason, x => x.Count);
    }
}
