using PharmaDesk.Models;

namespace PharmaDesk.Repositories.Interfaces;

public interface IOrderRepository : IRepository<Order>
{
    // One order with its items and the medicine of each item (read-only)
    Task<Order?> GetWithItemsAsync(int id);

    // All orders with this status, oldest first, with their items (read-only)
    Task<List<Order>> GetByStatusAsync(string status);

    Task<int> CountByStatusAsync(string status);
}
