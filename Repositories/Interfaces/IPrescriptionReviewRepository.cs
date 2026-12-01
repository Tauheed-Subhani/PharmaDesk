using PharmaDesk.Models;

namespace PharmaDesk.Repositories.Interfaces;

public interface IPrescriptionReviewRepository : IRepository<PrescriptionReview>
{
    // Reviews with their order, filtered, newest decision first (read-only)
    Task<List<PrescriptionReview>> SearchAsync(string? decision, string? reasonCategory, DateTime? fromUtc, DateTime? toUtcExclusive);

    // How many REJECTED reviews have each reason (inside the date range)
    Task<Dictionary<string, int>> CountRejectionsByReasonAsync(DateTime? fromUtc, DateTime? toUtcExclusive);
}
