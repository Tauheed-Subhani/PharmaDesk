using PharmaDesk.Models;
using PharmaDesk.ViewModels;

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

// The answer to "may this person see this prescription file?"
public enum PrescriptionAccess
{
    Allowed,
    NotFound,
    Forbidden
}

public class PrescriptionDownload
{
    public PrescriptionAccess Access { get; set; }
    public string? FullPath { get; set; }
    public string? ContentType { get; set; }
}

public interface IOrderService
{
    // ---------- Customer ----------

    // Turns the cart into an order. Does NOT take stock out (that happens when staff send it out).
    Task<PlaceOrderResult> PlaceOrderAsync(string userId, int? addressId, IFormFile? prescription);

    // An order with its items, but only if it belongs to this customer
    Task<Order?> GetOrderForCustomerAsync(int orderId, string userId);

    // All of this customer's orders, newest first
    Task<List<Order>> GetOrdersForCustomerAsync(string userId);

    // One of this customer's orders with the pharmacist's decision (null if it is not theirs)
    Task<OrderDetailsViewModel?> GetOrderDetailsForCustomerAsync(int orderId, string userId);

    // ---------- Pharmacist ----------

    // The pharmacist's queue: orders waiting for review, oldest first
    Task<List<Order>> GetPendingReviewAsync();

    Task<ReviewCounters> GetReviewCountersAsync();

    // An order that has a prescription, with its items (null if it has none or does not exist)
    Task<Order?> GetOrderForReviewAsync(int orderId);

    // Approve (moves to Processing) or reject (moves to Rejected). Rejecting needs a reason.
    Task<ServiceResult> ReviewAsync(int orderId, string pharmacistId, bool approve, string? reasonCategory, string? reasonNote);

    // ---------- Pharmacy staff ----------

    // Orders to send out (Processing) and orders on their way
    Task<StaffQueueViewModel> GetStaffQueueAsync();

    // Any order with its items and medicines (null if it does not exist)
    Task<Order?> GetOrderForStaffAsync(int orderId);

    // Processing -> On the Way. Takes the stock out and changes the status in ONE transaction.
    // If any item has too little stock nothing changes and the message lists the short items.
    Task<ServiceResult> MarkOnTheWayAsync(int orderId);

    // On the Way -> Delivered
    Task<ServiceResult> MarkDeliveredAsync(int orderId);

    // ---------- Prescription files ----------

    // Decides who may open a prescription: the pharmacist, or the customer who owns the order
    Task<PrescriptionDownload> GetPrescriptionAsync(int orderId, string userId, bool isPharmacist, bool isCustomer);
}
