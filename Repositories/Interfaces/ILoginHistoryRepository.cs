using PharmaDesk.Models;

namespace PharmaDesk.Repositories.Interfaces;

public interface ILoginHistoryRepository : IRepository<LoginHistory>
{
    // One page of login history, newest first, plus how many rows match in total (read-only).
    // success: null = all, true = only successful, false = only failed.
    Task<(List<LoginHistory> Items, int Total)> SearchAsync(
        string? emailContains, bool? success, DateTime? fromUtc, DateTime? toUtcExclusive, int skip, int take);
}
