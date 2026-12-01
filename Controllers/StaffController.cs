using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PharmaDesk.Models;

namespace PharmaDesk.Controllers
{
    // Pharmacy staff home. Only the PharmacyStaff role can open it.
    [Authorize(Roles = AppRoles.PharmacyStaff)]
    public class StaffController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }
    }
}
