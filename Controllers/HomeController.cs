using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using PharmaDesk.Models;
using PharmaDesk.Services;
using PharmaDesk.ViewModels;

namespace PharmaDesk.Controllers
{
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;
        private readonly IMedicineService _medicineService;

        public HomeController(ILogger<HomeController> logger, IMedicineService medicineService)
        {
            _logger = logger;
            _medicineService = medicineService;
        }

        // The home page is the shop itself: a search box, the categories and the medicines.
        // (q and categoryId let a link or a refresh keep the search.)
        public async Task<IActionResult> Index(string? q, int? categoryId)
        {
            var model = new CatalogViewModel
            {
                Search = q,
                CategoryId = categoryId,
                Categories = await _medicineService.GetCategoriesAsync(),
                Medicines = await _medicineService.GetCatalogAsync(q, categoryId)
            };
            return View(model);
        }

        public IActionResult Privacy()
        {
            return View();
        }

        // Shown when something crashes (an unexpected error). No technical details for the visitor.
        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }

        // Shown for a "not found" (404) and other error codes. Program.cs sends these requests here.
        // The status code of the response stays what it was (for example 404).
        // No [HttpGet] on purpose: the failed request is run again with its ORIGINAL method (maybe POST),
        // and a GET-only action would answer 405 and hide the real code (for example 400 or 401).
        [Route("Home/StatusCode/{code:int}")]
        public IActionResult StatusCodePage(int code)
        {
            var (title, message) = code switch
            {
                404 => ("Page not found", "We could not find that page. It may have been moved or removed."),
                400 => ("That request did not work", "Something in the request was not right. Please go back and try again."),
                405 => ("That action is not available", "This address cannot be used that way."),
                _ => ("Something went wrong", "We could not complete your request. Please try again.")
            };

            return View("StatusCode", new StatusCodeViewModel { Code = code, Title = title, Message = message });
        }
    }
}
