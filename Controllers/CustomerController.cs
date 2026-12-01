using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PharmaDesk.Models;

namespace PharmaDesk.Controllers
{
    // Customer home. Only the Customer role can open it.
    [Authorize(Roles = AppRoles.Customer)]
    public class CustomerController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }
    }
}
