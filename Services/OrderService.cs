using System.Net;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using PharmaDesk.Models;
using PharmaDesk.Repositories.Interfaces;
using PharmaDesk.ViewModels;

namespace PharmaDesk.Services;

// Business rules for orders.
// Order.Status is set ONLY in this class: when an order is placed (PlaceOrderAsync)
// and in ChangeStatusAsync (every later change).
public class OrderService : IOrderService
{
    private readonly ICartService _cartService;
    private readonly IAddressService _addressService;
    private readonly IOrderRepository _orders;
    private readonly IRepository<PrescriptionReview> _reviews;
    private readonly IFileStorage _fileStorage;
    private readonly IEmailService _emailService;
    private readonly INotificationService _notificationService;
    private readonly ICatalogBroadcaster _catalogBroadcaster;
    private readonly UserManager<IdentityUser> _users;
    private readonly ILogger<OrderService> _logger;

    public OrderService(
        ICartService cartService,
        IAddressService addressService,
        IOrderRepository orders,
        IRepository<PrescriptionReview> reviews,
        IFileStorage fileStorage,
        IEmailService emailService,
        INotificationService notificationService,
        ICatalogBroadcaster catalogBroadcaster,
        UserManager<IdentityUser> users,
        ILogger<OrderService> logger)
    {
        _cartService = cartService;
        _addressService = addressService;
        _orders = orders;
        _reviews = reviews;
        _fileStorage = fileStorage;
        _emailService = emailService;
        _notificationService = notificationService;
        _catalogBroadcaster = catalogBroadcaster;
        _users = users;
        _logger = logger;
    }

    // ==================== Customer ====================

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

        // 8. Tell the people who must act on it
        await NotifyOrderPlacedAsync(order, needsPrescription);

        return PlaceOrderResult.Ok(order.Id);
    }

    public async Task<Order?> GetOrderForCustomerAsync(int orderId, string userId)
    {
        var order = await _orders.GetWithItemsAsync(orderId);

        // Someone else's order looks exactly like a missing one
        if (order == null || order.UserId != userId) return null;
        return order;
    }

    public Task<List<Order>> GetOrdersForCustomerAsync(string userId)
    {
        return _orders.GetForCustomerAsync(userId);
    }

    public async Task<OrderDetailsViewModel?> GetOrderDetailsForCustomerAsync(int orderId, string userId)
    {
        // Returns null for a missing order AND for someone else's order
        var order = await GetOrderForCustomerAsync(orderId, userId);
        if (order == null) return null;

        var review = (await _reviews.FindAsync(r => r.OrderId == orderId)).FirstOrDefault();
        return new OrderDetailsViewModel { Order = order, Review = review };
    }

    // ==================== Pharmacy staff ====================

    public async Task<StaffQueueViewModel> GetStaffQueueAsync()
    {
        return new StaffQueueViewModel
        {
            Processing = await _orders.GetByStatusAsync(OrderStatus.Processing),
            OnTheWay = await _orders.GetByStatusAsync(OrderStatus.OnTheWay)
        };
    }

    public Task<Order?> GetOrderForStaffAsync(int orderId)
    {
        return _orders.GetWithItemsAsync(orderId);
    }

    public async Task<ServiceResult> MarkOnTheWayAsync(int orderId)
    {
        // Load the order, its items and each medicine. They are tracked, so every change
        // below (the status AND each medicine's stock) is saved together in one transaction.
        var order = await _orders.GetForUpdateWithItemsAsync(orderId);
        if (order == null)
            return ServiceResult.Fail("This order could not be found.");

        // Check the CURRENT status first
        if (order.Status != OrderStatus.Processing)
            return ServiceResult.Fail("This order is " + order.Status + ". Only a Processing order can be sent out.");

        // Check the stock of EVERY item before changing anything
        var shortItems = order.Items
            .Where(i => i.Medicine == null || i.Medicine.Stock < i.Quantity)
            .ToList();

        if (shortItems.Any())
        {
            var names = shortItems.Select(i =>
                (i.Medicine?.Name ?? "A medicine") + " (needs " + i.Quantity + ", " + (i.Medicine?.Stock ?? 0) + " in stock)");
            return ServiceResult.Fail("Not enough stock to send this order: " + string.Join(", ", names) + ". Nothing was changed.");
        }

        // Enough of everything: take the stock out and set the new status, saved as one
        var result = await ChangeStatusAsync(order, OrderStatus.OnTheWay, () =>
        {
            foreach (var item in order.Items)
            {
                item.Medicine!.Stock -= item.Quantity;
            }
            return Task.CompletedTask;
        });

        // Tell the customer (only after the change was saved)
        if (result.Success)
        {
            await SendOnTheWayEmailAsync(order);
            await NotifyStatusAsync(order, "Your order #" + order.Id + " is on the way.");

            // The stock changed, so people looking at the catalog should see the new numbers
            foreach (var item in order.Items)
            {
                await _catalogBroadcaster.MedicineChangedAsync(
                    item.MedicineId, "updated", item.Medicine?.Price, item.Medicine?.Stock);
            }
        }

        return result;
    }

    public async Task<ServiceResult> MarkDeliveredAsync(int orderId)
    {
        var order = await _orders.GetByIdAsync(orderId);
        if (order == null)
            return ServiceResult.Fail("This order could not be found.");

        if (order.Status != OrderStatus.OnTheWay)
            return ServiceResult.Fail("This order is " + order.Status + ". Only an order that is On the Way can be marked as delivered.");

        var result = await ChangeStatusAsync(order, OrderStatus.Delivered);

        if (result.Success)
        {
            await NotifyStatusAsync(order, "Your order #" + order.Id + " was delivered. Thank you!");
        }

        return result;
    }

    // ==================== Pharmacist ====================

    public Task<List<Order>> GetPendingReviewAsync()
    {
        return _orders.GetByStatusAsync(OrderStatus.PendingReview);
    }

    public async Task<ReviewCounters> GetReviewCountersAsync()
    {
        var startOfToday = DateTime.UtcNow.Date;
        var todays = await _reviews.FindAsync(r => r.DecidedAt >= startOfToday);

        return new ReviewCounters
        {
            WaitingForReview = await _orders.CountByStatusAsync(OrderStatus.PendingReview),
            ApprovedToday = todays.Count(r => r.Decision == ReviewDecision.Approved),
            RejectedToday = todays.Count(r => r.Decision == ReviewDecision.Rejected)
        };
    }

    public async Task<Order?> GetOrderForReviewAsync(int orderId)
    {
        var order = await _orders.GetWithItemsAsync(orderId);

        // A pharmacist only deals with orders that have a prescription
        if (order == null || order.PrescriptionFile == null) return null;
        return order;
    }

    public async Task<ServiceResult> ReviewAsync(
        int orderId, string pharmacistId, bool approve, string? reasonCategory, string? reasonNote)
    {
        // Load the order (tracked, so EF remembers its RowVersion for the concurrency check)
        var order = await _orders.GetByIdAsync(orderId);
        if (order == null || order.PrescriptionFile == null)
            return ServiceResult.Fail("This order could not be found.");

        // Check the CURRENT status first
        if (order.Status != OrderStatus.PendingReview)
            return ServiceResult.Fail("This order has already been reviewed.");

        var review = new PrescriptionReview
        {
            OrderId = order.Id,
            PharmacistId = pharmacistId,
            DecidedAt = DateTime.UtcNow
        };

        if (approve)
        {
            review.Decision = ReviewDecision.Approved;
        }
        else
        {
            // Rejecting needs a reason from the fixed list (checked here, never trust the browser)
            if (string.IsNullOrWhiteSpace(reasonCategory) || !RejectionReasons.All.Contains(reasonCategory))
                return ServiceResult.Fail("Choose a reason for rejecting this prescription.", "ReasonCategory");

            // "Other" needs a written explanation
            if (reasonCategory == RejectionReasons.Other && string.IsNullOrWhiteSpace(reasonNote))
                return ServiceResult.Fail("Please explain the reason.", "ReasonNote");

            review.Decision = ReviewDecision.Rejected;
            review.ReasonCategory = reasonCategory;
            review.ReasonNote = reasonCategory == RejectionReasons.Other ? reasonNote!.Trim() : null;
        }

        var newStatus = approve ? OrderStatus.Processing : OrderStatus.Rejected;

        // The status change and the review row are saved together, in ONE transaction
        var result = await ChangeStatusAsync(order, newStatus, async () => await _reviews.AddAsync(review));

        // Tell the customer about a rejection (approving sends no email)
        if (result.Success && !approve)
        {
            await SendRejectedEmailAsync(order, review);
        }

        // In-app notifications for every decision
        if (result.Success)
        {
            await NotifyReviewedAsync(order, approve, review);
        }

        return result;
    }

    // ==================== Prescription files ====================

    public async Task<PrescriptionDownload> GetPrescriptionAsync(
        int orderId, string userId, bool isPharmacist, bool isCustomer)
    {
        var order = await _orders.GetByIdAsync(orderId);
        if (order == null || order.PrescriptionFile == null)
            return new PrescriptionDownload { Access = PrescriptionAccess.NotFound };

        // Only the pharmacist, or the customer who owns the order
        var allowed = isPharmacist || (isCustomer && order.UserId == userId);
        if (!allowed)
            return new PrescriptionDownload { Access = PrescriptionAccess.Forbidden };

        var path = _fileStorage.GetPrescriptionPath(order.PrescriptionFile);
        if (path == null)
            return new PrescriptionDownload { Access = PrescriptionAccess.NotFound };

        var contentType = Path.GetExtension(path).ToLowerInvariant() switch
        {
            ".pdf" => "application/pdf",
            ".png" => "image/png",
            _ => "image/jpeg"
        };

        return new PrescriptionDownload { Access = PrescriptionAccess.Allowed, FullPath = path, ContentType = contentType };
    }

    // ==================== In-app notifications (for every change) ====================
    // Each one is saved first and then pushed live (see NotificationService).
    // A problem here is logged and never breaks the order action that caused it.

    // A new order: the pharmacists must review it, or the staff must send it out
    private async Task NotifyOrderPlacedAsync(Order order, bool needsPrescription)
    {
        try
        {
            if (needsPrescription)
            {
                await _notificationService.NotifyRoleAsync(AppRoles.Pharmacist,
                    "New prescription order #" + order.Id + " is waiting for your review.",
                    "/Pharmacist/Review/" + order.Id);
                await _notificationService.NotifyQueueChangedAsync(AppRoles.Pharmacist);
            }
            else
            {
                await _notificationService.NotifyRoleAsync(AppRoles.PharmacyStaff,
                    "New order #" + order.Id + " is ready to send out.",
                    "/Staff/Details/" + order.Id);
                await _notificationService.NotifyQueueChangedAsync(AppRoles.PharmacyStaff);
            }

            await _notificationService.NotifyUserAsync(order.UserId,
                "Your order #" + order.Id + " was placed. Status: " + order.Status + ".",
                "/Orders/Details/" + order.Id);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Could not send the new-order notifications for order {OrderId}", order.Id);
        }
    }

    // The pharmacist decided: tell the customer (and the staff if the order goes on)
    private async Task NotifyReviewedAsync(Order order, bool approve, PrescriptionReview review)
    {
        try
        {
            if (approve)
            {
                await _notificationService.NotifyRoleAsync(AppRoles.PharmacyStaff,
                    "Order #" + order.Id + " was approved and is ready to send out.",
                    "/Staff/Details/" + order.Id);
                await _notificationService.NotifyQueueChangedAsync(AppRoles.PharmacyStaff);

                await _notificationService.NotifyUserAsync(order.UserId,
                    "Your prescription for order #" + order.Id + " was approved. We are preparing your order.",
                    "/Orders/Details/" + order.Id);
            }
            else
            {
                // For "Other" the pharmacist's own words are more useful than the word "Other"
                var why = review.ReasonCategory == RejectionReasons.Other && !string.IsNullOrWhiteSpace(review.ReasonNote)
                    ? review.ReasonNote
                    : review.ReasonCategory;

                await _notificationService.NotifyUserAsync(order.UserId,
                    "Your prescription for order #" + order.Id + " was rejected: " + why,
                    "/Orders/Details/" + order.Id);
            }

            // One less order waiting for the pharmacists
            await _notificationService.NotifyQueueChangedAsync(AppRoles.Pharmacist);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Could not send the review notifications for order {OrderId}", order.Id);
        }
    }

    // The staff moved the order along: tell the customer, and refresh the staff queues
    private async Task NotifyStatusAsync(Order order, string message)
    {
        try
        {
            await _notificationService.NotifyUserAsync(order.UserId, message, "/Orders/Details/" + order.Id);
            await _notificationService.NotifyQueueChangedAsync(AppRoles.PharmacyStaff);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Could not send the status notification for order {OrderId}", order.Id);
        }
    }

    // ==================== Emails (only Rejected and On the Way) ====================

    // The customer is told when their prescription was rejected, with the reason.
    private async Task SendRejectedEmailAsync(Order order, PrescriptionReview review)
    {
        try
        {
            var email = await GetCustomerEmailAsync(order);
            if (email == null) return;

            // HtmlEncode: the pharmacist's note is text, never HTML
            var reason = WebUtility.HtmlEncode(review.ReasonCategory ?? "");
            var note = string.IsNullOrWhiteSpace(review.ReasonNote)
                ? ""
                : "<p>Note from the pharmacist: " + WebUtility.HtmlEncode(review.ReasonNote) + "</p>";

            await _emailService.SendAsync(
                email,
                "Your PharmaDesk order #" + order.Id + " could not be processed",
                "<p>Hello,</p>" +
                "<p>The pharmacist could not accept the prescription for your order <strong>#" + order.Id + "</strong>, " +
                "so the order was stopped.</p>" +
                "<p><strong>Reason:</strong> " + reason + "</p>" + note +
                "<p>Nothing was charged and no stock was used. " +
                "You can place a new order with a valid prescription.</p>" +
                "<p>PharmaDesk</p>");
        }
        catch (Exception ex)
        {
            // An email problem must never break the request
            _logger.LogError(ex, "Could not send the rejection email for order {OrderId}", order.Id);
        }
    }

    // The customer is told when their order leaves the pharmacy.
    private async Task SendOnTheWayEmailAsync(Order order)
    {
        try
        {
            var email = await GetCustomerEmailAsync(order);
            if (email == null) return;

            var rows = string.Concat(order.Items.Select(i =>
                "<li>" + WebUtility.HtmlEncode(i.Medicine?.Name ?? "Medicine") + " " +
                WebUtility.HtmlEncode(i.Medicine?.Strength ?? "") + " &times; " + i.Quantity + "</li>"));

            await _emailService.SendAsync(
                email,
                "Your PharmaDesk order #" + order.Id + " is on the way",
                "<p>Hello,</p>" +
                "<p>Good news: your order <strong>#" + order.Id + "</strong> is on the way.</p>" +
                "<ul>" + rows + "</ul>" +
                "<p><strong>Total: " + MoneyFormat.Rs(order.Total) + "</strong>. Please pay in cash when it arrives.</p>" +
                "<p>PharmaDesk</p>");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Could not send the on-the-way email for order {OrderId}", order.Id);
        }
    }

    private async Task<string?> GetCustomerEmailAsync(Order order)
    {
        var user = await _users.FindByIdAsync(order.UserId);
        return user?.Email;
    }

    // ==================== The ONE place a status changes ====================

    // Every status change after an order is placed goes through this method.
    //  1. It checks the order's CURRENT status against the allowed changes.
    //  2. It lets the caller add other changes (like a review row) to the same save.
    //  3. It saves everything in one transaction. The order's RowVersion (concurrency token)
    //     makes the save fail if somebody else changed the order after we read it.
    private async Task<ServiceResult> ChangeStatusAsync(Order order, string newStatus, Func<Task>? stageOtherChanges = null)
    {
        if (!OrderStatus.CanChange(order.Status, newStatus))
            return ServiceResult.Fail("This order is " + order.Status + " and cannot be changed to " + newStatus + ".");

        order.Status = newStatus;

        if (stageOtherChanges != null)
            await stageOtherChanges();

        try
        {
            await _orders.SaveAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            // Someone else changed this order (or one of its medicines) at the same moment.
            // Nothing was saved, so no stock was taken.
            return ServiceResult.Fail("This order was just changed by someone else. Nothing was saved. Please refresh the page.");
        }
        catch (DbUpdateException)
        {
            // For example the unique index on reviews: a decision already exists
            return ServiceResult.Fail("This order has already been updated.");
        }

        return ServiceResult.Ok();
    }
}
