using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PharmaDesk.Models;
using PharmaDesk.Services;

namespace PharmaDesk.Controllers
{
    // A customer's own orders. (Sprint 5 adds the order list and the status timeline.)
    [Authorize(Roles = AppRoles.Customer)]
    public class OrdersController : Controller
    {
        private readonly IOrderService _orderService;

        public OrdersController(IOrderService orderService)
        {
            _orderService = orderService;
        }

        // Shown right after an order is placed
        public async Task<IActionResult> Confirmation(int id)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;

            // Returns null for a missing order AND for someone else's order
            var order = await _orderService.GetOrderForCustomerAsync(id, userId);
            if (order == null) return NotFound();

            return View(order);
        }
    }
}
