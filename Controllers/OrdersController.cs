using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PharmaDesk.Models;
using PharmaDesk.Services;

namespace PharmaDesk.Controllers
{
    // A customer's own orders. A customer only ever sees their own.
    [Authorize(Roles = AppRoles.Customer)]
    public class OrdersController : Controller
    {
        private readonly IOrderService _orderService;

        public OrdersController(IOrderService orderService)
        {
            _orderService = orderService;
        }

        // The id of the logged-in customer, read from the login cookie
        private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

        // My orders: newest first
        public async Task<IActionResult> Index()
        {
            var orders = await _orderService.GetOrdersForCustomerAsync(UserId);
            return View(orders);
        }

        // One order with its status timeline
        public async Task<IActionResult> Details(int id)
        {
            // Returns null for a missing order AND for someone else's order
            var details = await _orderService.GetOrderDetailsForCustomerAsync(id, UserId);
            if (details == null) return NotFound();

            return View(details);
        }

        // Shown right after an order is placed
        public async Task<IActionResult> Confirmation(int id)
        {
            var order = await _orderService.GetOrderForCustomerAsync(id, UserId);
            if (order == null) return NotFound();

            return View(order);
        }
    }
}
