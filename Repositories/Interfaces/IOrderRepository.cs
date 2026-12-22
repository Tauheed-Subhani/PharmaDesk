using PharmaDesk.Models;

namespace PharmaDesk.Repositories.Interfaces;

public interface IOrderRepository : IRepository<Order>
{
    // One order with its items and the medicine of each item (read-only)
    Task<Order?> GetWithItemsAsync(int id);

    // The same, but TRACKED so it can be changed and saved (used when sending an order out)
    Task<Order?> GetForUpdateWithItemsAsync(int id);

    // All orders with this status, oldest first, with their items (read-only)
    Task<List<Order>> GetByStatusAsync(string status);

    // One customer's orders, newest first, with their items (read-only)
    Task<List<Order>> GetForCustomerAsync(string userId);

    Task<int> CountByStatusAsync(string status);

    // For the admin dashboard: the newest orders of all customers (read-only)
    Task<List<Order>> GetLatestAsync(int count);

    // For the admin: orders filtered by status, by an order number or customer name,
    // and by a date range (UTC), newest first (read-only)
    Task<List<Order>> SearchAsync(string? status, string? search, DateTime? fromUtc, DateTime? toUtcExclusive);
}
