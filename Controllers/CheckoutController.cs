using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PharmaDesk.Models;
using PharmaDesk.Services;
using PharmaDesk.ViewModels;

namespace PharmaDesk.Controllers
{
    // Checkout. Only logged-in customers. A guest who clicks Checkout is sent to
    // the login page and comes back here afterwards.
    [Authorize(Roles = AppRoles.Customer)]
    public class CheckoutController : Controller
    {
        private readonly ICartService _cartService;
        private readonly IAddressService _addressService;
        private readonly IOrderService _orderService;

        public CheckoutController(
            ICartService cartService,
            IAddressService addressService,
            IOrderService orderService)
        {
            _cartService = cartService;
            _addressService = addressService;
            _orderService = orderService;
        }

        // The id of the logged-in user, read from the login cookie
        private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var model = await BuildModelAsync(null);

            // Nothing to check out, or something in the cart is unavailable
            if (model.Cart.IsEmpty || model.Cart.HasUnavailableLines)
            {
                return RedirectToAction("Index", "Cart");
            }

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> PlaceOrder(int? addressId, IFormFile? prescription)
        {
            var result = await _orderService.PlaceOrderAsync(UserId, addressId, prescription);

            if (result.Success)
            {
                return RedirectToAction("Confirmation", "Orders", new { id = result.OrderId });
            }

            // Show the same page again with the reason
            ModelState.AddModelError(result.Field, result.Error!);

            var model = await BuildModelAsync(addressId);
            if (model.Cart.IsEmpty)
            {
                // The cart is empty (for example the order was already placed): go to the cart page
                TempData["Error"] = result.Error;
                return RedirectToAction("Index", "Cart");
            }

            return View("Index", model);
        }

        private async Task<CheckoutViewModel> BuildModelAsync(int? selectedAddressId)
        {
            var addresses = await _addressService.GetForUserAsync(UserId);

            return new CheckoutViewModel
            {
                Cart = await _cartService.GetCartAsync(),
                Addresses = addresses,
                // Keep the customer's choice, otherwise tick the first address
                SelectedAddressId = selectedAddressId ?? addresses.FirstOrDefault()?.Id
            };
        }
    }
}
