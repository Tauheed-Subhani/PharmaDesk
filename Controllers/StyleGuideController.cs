using Microsoft.AspNetCore.Mvc;

namespace PharmaDesk.Controllers
{
    // Shows every UI component in one place. Development only.
    public class StyleGuideController : Controller
    {
        private readonly IWebHostEnvironment _env;

        public StyleGuideController(IWebHostEnvironment env)
        {
            _env = env;
        }

        public IActionResult Index()
        {
            // Outside development the page does not exist
            if (!_env.IsDevelopment())
            {
                return NotFound();
            }

            return View();
        }
    }
}
