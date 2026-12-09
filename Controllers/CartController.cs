using KolevMetal.Data;
using KolevMetal.Services;
using KolevMetal.ViewModels.Cart;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace KolevMetal.Controllers
{
    public class CartController : Controller
    {
        private readonly ApplicationDbContext context;
        private readonly CartService cartService;

        public CartController(
            ApplicationDbContext context,
            CartService cartService)
        {
            this.context = context;
            this.cartService = cartService;
        }


        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var cart = await cartService.GetCartAsync();

            return View(cart);
        }


        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Add(
            int productId,
            int quantity)
        {
            if (quantity < 1 || quantity > 999)
            {
                return BadRequest();
            }

            var product = await context.Products
                .AsNoTracking()
                .Where(p =>
                    p.Id == productId &&
                    p.IsActive &&
                    p.Category.IsActive)
                .Select(p => new CartItemViewModel
                {
                    ProductId = p.Id,

                    Name = p.Name,

                    Price = p.Price,

                    CategoryName = p.Category.Name,

                    ImageUrl = p.Images
                        .OrderByDescending(i => i.IsMain)
                        .ThenBy(i => i.SortOrder)
                        .Select(i => i.ImagePath)
                        .FirstOrDefault()
                })
                .FirstOrDefaultAsync();

            if (product == null)
            {
                return NotFound();
            }

            var added = await cartService.AddAsync(
                product,
                quantity);

            if (!added)
            {
                return BadRequest();
            }

            TempData["CartMessage"] =
                "Продуктът е добавен в количката.";

            return RedirectToAction("Index", "Product");
        }


        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Update(
            int productId,
            int quantity)
        {
            if (quantity < 1 || quantity > 999)
            {
                return BadRequest();
            }

            await cartService.UpdateAsync(
                productId,
                quantity);

            return RedirectToAction(nameof(Index));
        }


        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Remove(int productId)
        {
            await cartService.RemoveAsync(productId);

            return RedirectToAction(nameof(Index));
        }


        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Clear()
        {
            await cartService.ClearAsync();

            return RedirectToAction(nameof(Index));
        }
    }
}