using System.Security.Claims;
using System.Text.Json;
using System.Data;
using KolevMetal.Data;
using KolevMetal.Entities;
using KolevMetal.Entities.Enums;
using KolevMetal.ViewModels.Cart;
using KolevMetal.ViewModels.Order;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace KolevMetal.Controllers
{
    public class OrderController : Controller
    {
        private readonly ApplicationDbContext context;

        private const string CartKey = "ShoppingCart";
        private const string SuccessKey = "LastSuccessfulOrder";

        public OrderController(ApplicationDbContext context)
        {
            this.context = context;
        }

        // GET: Checkout
        [HttpGet]
        public IActionResult Checkout()
        {
            var cart = GetCart();

            if (!cart.Items.Any())
            {
                return RedirectToAction("Index", "Cart");
            }

            var model = new CheckoutViewModel
            {
                Cart = cart
            };

            return View(model);
        }

        // POST: Checkout
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Checkout(
            CheckoutViewModel model)
        {
            var cart = GetCart();

            if (!cart.Items.Any())
            {
                return RedirectToAction("Index", "Cart");
            }

            model.Cart = cart;

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            await using var transaction =
                await context.Database.BeginTransactionAsync(
                    IsolationLevel.Serializable);

            var productIds = cart.Items
                .Select(i => i.ProductId)
                .ToList();

            var products = await context.Products
                .Where(p => productIds.Contains(p.Id))
                .ToDictionaryAsync(p => p.Id);

            // Validate products
            foreach (var item in cart.Items)
            {
                if (!products.TryGetValue(
                    item.ProductId, out var product)
                    || !product.IsActive)
                {
                    ModelState.AddModelError(
                        string.Empty,
                        $"Продуктът „{item.Name}“ вече не е достъпен.");

                    continue;
                }

                if (item.Quantity < 1 ||
                    item.Quantity > product.StockQuantity)
                {
                    ModelState.AddModelError(
                        string.Empty,
                        $"Избраното количество за „{item.Name}“ " +
                        "не може да бъде изпълнено.");
                }

                if (item.Price != product.Price)
                {
                    item.Price = product.Price;

                    ModelState.AddModelError(
                        string.Empty,
                        $"Цената на „{item.Name}“ е актуализирана. " +
                        "Моля, прегледайте поръчката отново.");
                }
            }

            if (!ModelState.IsValid)
            {
                SaveCart(cart);

                await transaction.RollbackAsync();

                return View(model);
            }

            // Create order
            var order = new Order
            {
                OrderNumber = GenerateOrderNumber(),

                UserId = User.FindFirstValue(
                    ClaimTypes.NameIdentifier),

                CustomerName = model.CustomerName.Trim(),

                Email = model.Email.Trim(),

                Phone = model.Phone.Trim(),

                DeliveryAddress = model.DeliveryAddress.Trim(),

                Notes = model.Notes?.Trim(),

                Status = OrderStatus.Pending,

                CreatedOn = DateTime.UtcNow,

                TotalAmount = 0
            };

            // Create order items
            foreach (var item in cart.Items)
            {
                var product = products[item.ProductId];

                var orderItem = new OrderItem
                {
                    ProductId = product.Id,

                    ProductName = product.Name,

                    Quantity = item.Quantity,

                    UnitPrice = product.Price
                };

                order.OrderItems.Add(orderItem);

                order.TotalAmount +=
                    product.Price * item.Quantity;

                // Update stock
                product.StockQuantity -= item.Quantity;

                product.UpdatedOn = DateTime.UtcNow;
            }

            context.Orders.Add(order);

            await context.SaveChangesAsync();

            await transaction.CommitAsync();

            // Save success information
            var successModel = new OrderSuccessViewModel
            {
                OrderNumber = order.OrderNumber,

                CustomerName = order.CustomerName,

                TotalAmount = order.TotalAmount,

                TotalQuantity = order.OrderItems
                    .Sum(i => i.Quantity),

                CreatedOn = order.CreatedOn
            };

            HttpContext.Session.SetString(
                SuccessKey,
                JsonSerializer.Serialize(successModel));

            // Clear shopping cart
            HttpContext.Session.Remove(CartKey);

            return RedirectToAction(nameof(Success));
        }

        // GET: Success
        [HttpGet]
        public IActionResult Success()
        {
            var successJson =
                HttpContext.Session.GetString(SuccessKey);

            if (string.IsNullOrEmpty(successJson))
            {
                return RedirectToAction("Index", "Home");
            }

            var model = JsonSerializer
                .Deserialize<OrderSuccessViewModel>(successJson);

            if (model == null)
            {
                return RedirectToAction("Index", "Home");
            }

            return View(model);
        }

        // Get cart from session
        private CartViewModel GetCart()
        {
            var cartJson =
                HttpContext.Session.GetString(CartKey);

            if (string.IsNullOrEmpty(cartJson))
            {
                return new CartViewModel();
            }

            return JsonSerializer
                .Deserialize<CartViewModel>(cartJson)
                ?? new CartViewModel();
        }

        // Save cart in session
        private void SaveCart(CartViewModel cart)
        {
            HttpContext.Session.SetString(
                CartKey,
                JsonSerializer.Serialize(cart));
        }

        // Generate unique order number
        private string GenerateOrderNumber()
        {
            return $"KM-{DateTime.UtcNow:yyyyMMdd}-" +
                   Guid.NewGuid().ToString("N").ToUpperInvariant();
        }
    }
}