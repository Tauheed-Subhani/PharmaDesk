using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PharmaDesk.Models;
using PharmaDesk.Services;

namespace PharmaDesk.Controllers
{
    // The admin can LOOK at orders. There are no POST actions here on purpose:
    // the admin cannot change an order's status or override the pharmacist.
    [Authorize(Roles = AppRoles.Admin)]
    [Route("Admin/Orders")]
    public class AdminOrdersController : Controller
    {
        private readonly IAdminService _adminService;

        public AdminOrdersController(IAdminService adminService)
        {
            _adminService = adminService;
        }

        [HttpGet("")]
        public async Task<IActionResult> Index(string? status, string? search, DateTime? from, DateTime? to)
        {
            var model = await _adminService.GetOrdersAsync(status, search, from, to);
            return View(model);
        }

        [HttpGet("Details/{id:int}")]
        public async Task<IActionResult> Details(int id)
        {
            var model = await _adminService.GetOrderDetailsAsync(id);
            if (model == null) return NotFound();

            return View(model);
        }
    }
}
