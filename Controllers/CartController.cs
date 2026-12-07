using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using PharmaDesk.Models;
using PharmaDesk.Services;

namespace PharmaDesk.Controllers
{
    // The cart. Open to guests: it lives in Session, not in the database.
    public class CartController : Controller
    {
        private readonly ICartService _cartService;

        public CartController(ICartService cartService)
        {
            _cartService = cartService;
        }

        // Only guests and customers use the cart (checked on the server, not only hidden in the menu)
        public override void OnActionExecuting(ActionExecutingContext context)
        {
            if (!AppRoles.CanShop(User))
            {
                context.Result = Forbid();
            }
        }

        // The cart page
        public async Task<IActionResult> Index()
        {
            var cart = await _cartService.GetCartAsync();
            return View(cart);
        }

        // Called by jQuery after a change: returns only the cart body (lines + total)
        public async Task<IActionResult> Items()
        {
            var cart = await _cartService.GetCartAsync();
            return PartialView("_CartBody", cart);
        }

        // The three actions below are AJAX posts. They return small JSON.

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Add(int medicineId, int quantity = 1)
        {
            var result = await _cartService.AddAsync(medicineId, quantity);
            return Json(new { success = result.Success, message = result.Message, count = result.Count });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Update(int medicineId, int quantity)
        {
            var result = await _cartService.SetQuantityAsync(medicineId, quantity);
            return Json(new { success = result.Success, message = result.Message, count = result.Count });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Remove(int medicineId)
        {
            var result = _cartService.Remove(medicineId);
            return Json(new { success = result.Success, message = result.Message, count = result.Count });
        }
    }
}
