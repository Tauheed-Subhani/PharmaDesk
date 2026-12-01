using PharmaDesk.ViewModels;

namespace PharmaDesk.Services;

// What an Add / Update call returns to the browser
public class CartActionResult
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;

    // Total number of items in the cart after the action (for the navbar)
    public int Count { get; set; }
}

public interface ICartService
{
    // Number of items in the cart (read from Session, no database call)
    int GetCount();

    // The cart with fresh prices and stock from the database
    Task<CartViewModel> GetCartAsync();

    Task<CartActionResult> AddAsync(int medicineId, int quantity);
    Task<CartActionResult> SetQuantityAsync(int medicineId, int quantity);
    CartActionResult Remove(int medicineId);

    // Empties the cart (used after an order is placed)
    void Clear();
}
