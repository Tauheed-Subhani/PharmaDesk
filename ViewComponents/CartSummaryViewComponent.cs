using Microsoft.AspNetCore.Mvc;
using PharmaDesk.Services;

namespace PharmaDesk.ViewComponents
{
    // The cart link with the item count, shown in the navbar
    public class CartSummaryViewComponent : ViewComponent
    {
        private readonly ICartService _cartService;

        public CartSummaryViewComponent(ICartService cartService)
        {
            _cartService = cartService;
        }

        public IViewComponentResult Invoke()
        {
            // The count comes from Session, so this needs no database query
            return View(_cartService.GetCount());
        }
    }
}
