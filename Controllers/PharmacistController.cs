using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PharmaDesk.Models;

namespace PharmaDesk.Controllers
{
    // Pharmacist home. Only the Pharmacist role can open it.
    [Authorize(Roles = AppRoles.Pharmacist)]
    public class PharmacistController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }
    }
}
