using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PharmaDesk.Models;
using PharmaDesk.Services;

namespace PharmaDesk.Controllers
{
    // Every login attempt and registration, with filters and pages. Read-only.
    [Authorize(Roles = AppRoles.Admin)]
    [Route("Admin/LoginHistory")]
    public class AdminLoginHistoryController : Controller
    {
        private readonly IAdminService _adminService;

        public AdminLoginHistoryController(IAdminService adminService)
        {
            _adminService = adminService;
        }

        [HttpGet("")]
        // The page number is called "pageNumber" because "page" is a reserved route name in ASP.NET
        public async Task<IActionResult> Index(string? email, string? result, DateTime? from, DateTime? to, int pageNumber = 1)
        {
            var model = await _adminService.GetLoginHistoryAsync(email, result, from, to, pageNumber);
            return View(model);
        }
    }
}
