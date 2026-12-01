using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PharmaDesk.Models;
using PharmaDesk.Services;

namespace PharmaDesk.Controllers
{
    // Checkout. Only logged-in customers. A guest who clicks Checkout is sent to
    // the login page and comes back here afterwards.
    // (Sprint 3b adds the address book, prescription upload and placing the order.)
    [Authorize(Roles = AppRoles.Customer)]
    public class CheckoutController : Controller
    {
        private readonly ICartService _cartService;

        public CheckoutController(ICartService cartService)
        {
            _cartService = cartService;
        }

        public async Task<IActionResult> Index()
        {
            var cart = await _cartService.GetCartAsync();

            // Nothing to check out, or something in the cart is unavailable
            if (cart.IsEmpty || cart.HasUnavailableLines)
            {
                return RedirectToAction("Index", "Cart");
            }

            return View(cart);
        }
    }
}
