using PharmaDesk.Models;

namespace PharmaDesk.Services;

public class PlaceOrderResult
{
    public bool Success { get; private set; }
    public string? Error { get; private set; }

    // Which form field the error belongs to ("addressId", "prescription") or empty for the whole form
    public string Field { get; private set; } = string.Empty;

    public int OrderId { get; private set; }

    public static PlaceOrderResult Ok(int orderId) => new PlaceOrderResult { Success = true, OrderId = orderId };

    public static PlaceOrderResult Fail(string error, string field = "") =>
        new PlaceOrderResult { Success = false, Error = error, Field = field };
}

public interface IOrderService
{
    // Turns the cart into an order. Does NOT take stock out (that happens when staff send it out).
    Task<PlaceOrderResult> PlaceOrderAsync(string userId, int? addressId, IFormFile? prescription);

    // An order with its items, but only if it belongs to this customer
    Task<Order?> GetOrderForCustomerAsync(int orderId, string userId);
}
