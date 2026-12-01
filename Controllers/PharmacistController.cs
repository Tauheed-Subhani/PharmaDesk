using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PharmaDesk.Models;
using PharmaDesk.Services;
using PharmaDesk.ViewModels;

namespace PharmaDesk.Controllers
{
    // The pharmacist reviews prescription orders: approve, or reject with a reason.
    // Only the Pharmacist role can use these pages.
    [Authorize(Roles = AppRoles.Pharmacist)]
    public class PharmacistController : Controller
    {
        private readonly IOrderService _orderService;

        public PharmacistController(IOrderService orderService)
        {
            _orderService = orderService;
        }

        // The id of the logged-in pharmacist, read from the login cookie
        private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

        // The queue: orders waiting for review
        public async Task<IActionResult> Index()
        {
            return View(await BuildQueueAsync());
        }

        // Only the counters and the table. jQuery asks for this when a live message says the queue changed.
        public async Task<IActionResult> QueueBody()
        {
            return PartialView("_QueueBody", await BuildQueueAsync());
        }

        private async Task<PharmacistQueueViewModel> BuildQueueAsync()
        {
            return new PharmacistQueueViewModel
            {
                Counters = await _orderService.GetReviewCountersAsync(),
                Orders = await _orderService.GetPendingReviewAsync()
            };
        }

        // One order with its prescription and the Approve / Reject buttons
        [HttpGet]
        public async Task<IActionResult> Review(int id)
        {
            var order = await _orderService.GetOrderForReviewAsync(id);
            if (order == null) return NotFound();

            return View(new ReviewPageViewModel { Order = order });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Approve(int id)
        {
            var result = await _orderService.ReviewAsync(id, UserId, approve: true, null, null);

            if (result.Success)
            {
                TempData["Success"] = "Order #" + id + " approved. It now goes to the pharmacy.";
                return RedirectToAction(nameof(Index));
            }

            // For example "already reviewed": show the order page again with the reason
            TempData["Error"] = result.Error;
            return RedirectToAction(nameof(Review), new { id });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Reject(int id, string? reasonCategory, string? reasonNote)
        {
            var result = await _orderService.ReviewAsync(id, UserId, approve: false, reasonCategory, reasonNote);

            if (result.Success)
            {
                TempData["Success"] = "Order #" + id + " rejected.";
                return RedirectToAction(nameof(Index));
            }

            var order = await _orderService.GetOrderForReviewAsync(id);
            if (order == null) return NotFound();

            // Show the page again with the message next to the right field, keeping what was typed
            ModelState.AddModelError(result.Field == "" ? "Reject" : result.Field, result.Error!);
            return View("Review", new ReviewPageViewModel
            {
                Order = order,
                Reject = new RejectFormModel { ReasonCategory = reasonCategory, ReasonNote = reasonNote }
            });
        }
    }
}
