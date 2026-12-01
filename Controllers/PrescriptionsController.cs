using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PharmaDesk.Models;
using PharmaDesk.Services;

namespace PharmaDesk.Controllers
{
    // The ONLY way to open a prescription file. The files are stored outside wwwroot,
    // so this action decides who may see one: the pharmacist, or the customer who owns the order.
    [Authorize]
    public class PrescriptionsController : Controller
    {
        private readonly IOrderService _orderService;

        public PrescriptionsController(IOrderService orderService)
        {
            _orderService = orderService;
        }

        [HttpGet("Prescriptions/{orderId:int}")]
        public async Task<IActionResult> Show(int orderId)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;

            var download = await _orderService.GetPrescriptionAsync(
                orderId, userId, User.IsInRole(AppRoles.Pharmacist), User.IsInRole(AppRoles.Customer));

            if (download.Access == PrescriptionAccess.NotFound) return NotFound();
            if (download.Access == PrescriptionAccess.Forbidden) return Forbid();

            // A prescription is private: do not let the browser or a proxy keep a copy
            Response.Headers["Cache-Control"] = "private, no-store";
            Response.Headers["X-Content-Type-Options"] = "nosniff";

            return PhysicalFile(download.FullPath!, download.ContentType!);
        }
    }
}
