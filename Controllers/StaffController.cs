using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PharmaDesk.Models;
using PharmaDesk.Services;

namespace PharmaDesk.Controllers
{
    // Pharmacy staff: send approved orders out, then mark them as delivered.
    // Only the PharmacyStaff role can use these pages. (The admin cannot change order statuses.)
    [Authorize(Roles = AppRoles.PharmacyStaff)]
    public class StaffController : Controller
    {
        private readonly IOrderService _orderService;

        public StaffController(IOrderService orderService)
        {
            _orderService = orderService;
        }

        // Two lists: orders to send out, and orders on their way
        public async Task<IActionResult> Index()
        {
            var queue = await _orderService.GetStaffQueueAsync();
            return View(queue);
        }

        // Only the counters and the lists. jQuery asks for this when a live message says a queue changed.
        public async Task<IActionResult> QueueBody()
        {
            var queue = await _orderService.GetStaffQueueAsync();
            return PartialView("_StaffQueueBody", queue);
        }

        // One order with the address, the items and the stock
        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var order = await _orderService.GetOrderForStaffAsync(id);
            if (order == null) return NotFound();

            return View(order);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MarkOnTheWay(int id)
        {
            var result = await _orderService.MarkOnTheWayAsync(id);

            if (result.Success)
                TempData["Success"] = "Order #" + id + " is on the way. The stock was updated.";
            else
                TempData["Error"] = result.Error;

            return RedirectToAction(nameof(Details), new { id });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MarkDelivered(int id)
        {
            var result = await _orderService.MarkDeliveredAsync(id);

            if (result.Success)
                TempData["Success"] = "Order #" + id + " was marked as delivered.";
            else
                TempData["Error"] = result.Error;

            return RedirectToAction(nameof(Details), new { id });
        }
    }
}
