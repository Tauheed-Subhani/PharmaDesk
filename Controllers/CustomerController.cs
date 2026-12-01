using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PharmaDesk.Models;
using PharmaDesk.Services;

namespace PharmaDesk.Controllers
{
    // Customer home. Only the Customer role can open it.
    [Authorize(Roles = AppRoles.Customer)]
    public class CustomerController : Controller
    {
        private readonly IOrderService _orderService;

        public CustomerController(IOrderService orderService)
        {
            _orderService = orderService;
        }

        public async Task<IActionResult> Index()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;

            // The three most recent orders. The full list is on the My orders page.
            var orders = await _orderService.GetOrdersForCustomerAsync(userId);
            return View(orders.Take(3).ToList());
        }
    }
}
