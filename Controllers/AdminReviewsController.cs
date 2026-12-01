using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PharmaDesk.Models;
using PharmaDesk.Services;

namespace PharmaDesk.Controllers
{
    // The history of every pharmacist decision. Read-only.
    [Authorize(Roles = AppRoles.Admin)]
    [Route("Admin/Reviews")]
    public class AdminReviewsController : Controller
    {
        private readonly IAdminService _adminService;

        public AdminReviewsController(IAdminService adminService)
        {
            _adminService = adminService;
        }

        [HttpGet("")]
        public async Task<IActionResult> Index(string? decision, string? reason, DateTime? from, DateTime? to)
        {
            var model = await _adminService.GetReviewsAsync(decision, reason, from, to);
            return View(model);
        }
    }
}
