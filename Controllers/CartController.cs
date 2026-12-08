using KolevMetal.Data;
using KolevMetal.ViewModels.Cart;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;

namespace KolevMetal.Controllers
{
    public class CartController:Controller
    {
        private readonly ApplicationDbContext context;

        private const string CartKey = "ShoppingCart";

        public CartController(ApplicationDbContext context)
        {
            this.context = context;
        }

       
        public IActionResult Index()
        {
            var cart = GetCart();

            return View(cart);
        }

      
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Add(int productId, int quantity)
        {
            if (quantity < 1 || quantity > 999)
            {
                return BadRequest();
            }

            var product = await context.Products
                .Where(p => p.Id == productId
                 && p.IsActive
                 && p.Category.IsActive)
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

            var cart = GetCart();

            var existingItem = cart.Items
                .FirstOrDefault(i => i.ProductId == productId);

            if (existingItem != null)
            {
                if (existingItem.Quantity + quantity > 999)
                {
                    return BadRequest();
                }

                existingItem.Quantity += quantity;
                existingItem.Price = product.Price;
            }
            else
            {
                product.Quantity = quantity;

                cart.Items.Add(product);
            }

            SaveCart(cart);

            TempData["CartMessage"] =
                "Продуктът е добавен в количката.";

            return RedirectToAction("Index", "Product");
        }

      
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Update(int productId, int quantity)
        {
            if (quantity < 1 || quantity > 999)
            {
                return BadRequest();
            }

            var cart = GetCart();

            var item = cart.Items
                .FirstOrDefault(i => i.ProductId == productId);

            if (item != null)
            {
                item.Quantity = quantity;

                SaveCart(cart);
            }

            return RedirectToAction(nameof(Index));
        }

     
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Remove(int productId)
        {
            var cart = GetCart();

            var item = cart.Items
                .FirstOrDefault(i => i.ProductId == productId);

            if (item != null)
            {
                cart.Items.Remove(item);

                SaveCart(cart);
            }

            return RedirectToAction(nameof(Index));
        }


        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Clear()
        {
            HttpContext.Session.Remove(CartKey);

            return RedirectToAction(nameof(Index));
        }

     
        private CartViewModel GetCart()
        {
            var cartJson = HttpContext.Session.GetString(CartKey);

            if (string.IsNullOrEmpty(cartJson))
            {
                return new CartViewModel();
            }

            return JsonSerializer
                .Deserialize<CartViewModel>(cartJson)
                ?? new CartViewModel();
        }

       
        private void SaveCart(CartViewModel cart)
        {
            var cartJson = JsonSerializer.Serialize(cart);

            HttpContext.Session.SetString(CartKey, cartJson);
        }
    }
}
