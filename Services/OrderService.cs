using PharmaDesk.Models;
using PharmaDesk.Repositories.Interfaces;

namespace PharmaDesk.Services;

// Business rules for orders.
// Order.Status is set ONLY in this class.
public class OrderService : IOrderService
{
    private readonly ICartService _cartService;
    private readonly IAddressService _addressService;
    private readonly IOrderRepository _orders;
    private readonly IFileStorage _fileStorage;

    public OrderService(
        ICartService cartService,
        IAddressService addressService,
        IOrderRepository orders,
        IFileStorage fileStorage)
    {
        _cartService = cartService;
        _addressService = addressService;
        _orders = orders;
        _fileStorage = fileStorage;
    }

    public async Task<PlaceOrderResult> PlaceOrderAsync(string userId, int? addressId, IFormFile? prescription)
    {
        // 1. Reload the cart. Prices and stock come from the database RIGHT NOW.
        var cart = await _cartService.GetCartAsync();

        if (cart.IsEmpty)
            return PlaceOrderResult.Fail("Your cart is empty.");

        if (cart.HasUnavailableLines)
            return PlaceOrderResult.Fail("Some items in your cart are no longer available. Please remove them first.");

        // If stock dropped, the cart lowered a quantity. Do not order something different
        // from what the customer saw: ask them to look again.
        if (cart.Lines.Any(l => l.Problem != null))
            return PlaceOrderResult.Fail("Stock changed while you were checking out. Please review your cart and try again.");

        // 2. The address must be one of THIS customer's addresses
        if (addressId == null)
            return PlaceOrderResult.Fail("Choose a delivery address.", "addressId");

        var address = await _addressService.GetOwnAsync(addressId.Value, userId);
        if (address == null)
            return PlaceOrderResult.Fail("Choose a delivery address.", "addressId");

        // 3. A prescription is REQUIRED if any medicine needs one (checked here, never trust JavaScript)
        var needsPrescription = cart.HasPrescriptionItem;
        if (needsPrescription)
        {
            if (prescription == null || prescription.Length == 0)
                return PlaceOrderResult.Fail("Attach your prescription. One of your medicines needs it.", "prescription");

            var fileError = _fileStorage.ValidatePrescription(prescription);
            if (fileError != null)
                return PlaceOrderResult.Fail(fileError, "prescription");
        }

        // 4. Build the order from the database values (not from anything the browser sent)
        var order = new Order
        {
            UserId = userId,
            PaymentMethod = Order.CashOnDelivery,
            CreatedAt = DateTime.UtcNow,

            // Prescription orders wait for the pharmacist. All others go straight to the pharmacy.
            Status = needsPrescription ? OrderStatus.PendingReview : OrderStatus.Processing,

            // Copy of the address, so later edits never change this order
            ShipFullName = address.FullName,
            ShipPhone = address.Phone,
            ShipLine1 = address.Line1,
            ShipLine2 = address.Line2,
            ShipCity = address.City,
            ShipProvince = address.Province,
            ShipPostalCode = address.PostalCode
        };

        foreach (var line in cart.Lines)
        {
            order.Items.Add(new OrderItem
            {
                MedicineId = line.MedicineId,
                Quantity = line.Quantity,
                UnitPrice = line.UnitPrice // price at order time
            });
        }
        order.Total = order.Items.Sum(i => i.UnitPrice * i.Quantity);

        // 5. Save the prescription privately, then the order
        string? savedFile = null;
        if (needsPrescription)
        {
            savedFile = await _fileStorage.SavePrescriptionAsync(prescription!);
            order.PrescriptionFile = savedFile;
        }

        try
        {
            await _orders.AddAsync(order);
            await _orders.SaveAsync();
        }
        catch
        {
            // The order was not saved, so do not leave the prescription file behind
            _fileStorage.DeletePrescription(savedFile);
            throw;
        }

        // 6. NO stock is deducted here. That happens when staff send the order out.

        // 7. The order is placed: empty the cart
        _cartService.Clear();

        return PlaceOrderResult.Ok(order.Id);
    }

    public async Task<Order?> GetOrderForCustomerAsync(int orderId, string userId)
    {
        var order = await _orders.GetWithItemsAsync(orderId);

        // Someone else's order looks exactly like a missing one
        if (order == null || order.UserId != userId) return null;
        return order;
    }
}
