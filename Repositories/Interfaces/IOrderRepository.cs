using PharmaDesk.Models;

namespace PharmaDesk.Repositories.Interfaces;

public interface IOrderRepository : IRepository<Order>
{
    // One order with its items and the medicine of each item (read-only)
    Task<Order?> GetWithItemsAsync(int id);
}
