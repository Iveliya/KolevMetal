using System.Security.Claims;
using System.Text.Json;
using System.Data;
using KolevMetal.Data;
using KolevMetal.Entities;
using KolevMetal.Entities.Enums;
using KolevMetal.ViewModels.Cart;
using KolevMetal.ViewModels.Order;
using KolevMetal.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;

namespace KolevMetal.Controllers
{
    public class OrderController : Controller
    {
        private readonly ApplicationDbContext context;

        private readonly UserManager<ApplicationUser> userManager;

        private readonly CartService cartService;

        private readonly IEmailService emailService;

        private string SuccessKey =>
            "LastSuccessfulOrder:" +
            (User.FindFirstValue(ClaimTypes.NameIdentifier)
                ?? "Guest");


        public OrderController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager,
            CartService cartService,
            IEmailService emailService)
        {
            this.context = context;

            this.userManager = userManager;

            this.cartService = cartService;
            this.emailService = emailService;
        }


        // GET: Checkout
        [HttpGet]
        public async Task<IActionResult> Checkout()
        {
            var cart = await cartService.GetCartAsync();

            if (!cart.Items.Any())
            {
                return RedirectToAction("Index", "Cart");
            }

            var model = new CheckoutViewModel
            {
                Cart = cart
            };

            if (User.Identity?.IsAuthenticated == true)
            {
                var user = await userManager.GetUserAsync(User);

                if (user != null)
                {
                    model.CustomerName =
                        $"{user.FirstName} {user.LastName}";

                    model.Email = user.Email ?? string.Empty;

                    model.Phone = user.PhoneNumber ?? string.Empty;
                }
            }

            return View(model);
        }


        // POST: Checkout
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Checkout(
            CheckoutViewModel model)
        {
            await using var transaction =
                await context.Database.BeginTransactionAsync(
                    IsolationLevel.Serializable);

            var cart = await cartService.GetCartAsync();

            if (!cart.Items.Any())
            {
                await transaction.RollbackAsync();

                return RedirectToAction("Index", "Cart");
            }

            model.Cart = cart;

            if (!ModelState.IsValid)
            {
                await transaction.RollbackAsync();

                return View(model);
            }

            var productIds = cart.Items
                .Select(i => i.ProductId)
                .ToList();

            var products = await context.Products
                .Include(p => p.Category)
                .Where(p => productIds.Contains(p.Id))
                .ToDictionaryAsync(p => p.Id);


            // Validate products
            foreach (var item in cart.Items)
            {
                if (!products.TryGetValue(
                    item.ProductId, out var product)
                    || !product.IsActive
                    || !product.Category.IsActive)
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
                cartService.RefreshGuestCart(cart);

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


            // Save order
            context.Orders.Add(order);

            await context.SaveChangesAsync();


            // Clear authenticated user's shopping cart
            if (User.Identity?.IsAuthenticated == true)
            {
                await cartService.ClearAsync();
            }


            // Commit database transaction
            await transaction.CommitAsync();


            // Clear guest shopping cart
            if (User.Identity?.IsAuthenticated != true)
            {
                await cartService.ClearAsync();
            }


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

            // Send notifications only after the order is committed.
            await SendOrderEmailsAsync(order);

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


        // GET: MyOrders
        [HttpGet]
        [Authorize]
        public async Task<IActionResult> MyOrders()
        {
            var userId = userManager.GetUserId(User);

            if (userId == null)
            {
                return Challenge();
            }

            var orders = await context.Orders
                .AsNoTracking()
                .Where(o => o.UserId == userId)
                .OrderByDescending(o => o.CreatedOn)
                .Select(o => new OrderHistoryViewModel
                {
                    Id = o.Id,

                    OrderNumber = o.OrderNumber,

                    CreatedOn = o.CreatedOn,

                    TotalAmount = o.TotalAmount,

                    Status = o.Status,

                    Items = o.OrderItems
                        .Select(i => new OrderItemViewModel
                        {
                            ProductName = i.ProductName,

                            Quantity = i.Quantity,

                            UnitPrice = i.UnitPrice
                        })
                        .ToList()
                })
                .ToListAsync();

            return View(orders);
        }


        // GET: Details
        [HttpGet]
        [Authorize]
        public async Task<IActionResult> Details(int id)
        {
            var userId = userManager.GetUserId(User);

            if (userId == null)
            {
                return Challenge();
            }

            var order = await context.Orders
                .AsNoTracking()
                .Where(o =>
                    o.Id == id &&
                    o.UserId == userId)
                .Select(o => new OrderDetailsViewModel
                {
                    Id = o.Id,

                    OrderNumber = o.OrderNumber,

                    CreatedOn = o.CreatedOn,

                    TotalAmount = o.TotalAmount,

                    Status = o.Status,

                    CustomerName = o.CustomerName,

                    Email = o.Email,

                    Phone = o.Phone,

                    DeliveryAddress = o.DeliveryAddress,

                    Notes = o.Notes,

                    Items = o.OrderItems
                        .Select(i => new OrderItemViewModel
                        {
                            ProductName = i.ProductName,

                            Quantity = i.Quantity,

                            UnitPrice = i.UnitPrice
                        })
                        .ToList()
                })
                .FirstOrDefaultAsync();

            if (order == null)
            {
                return NotFound();
            }

            return View(order);
        }


        private async Task SendOrderEmailsAsync(Order order)
        {
            var items = string.Join("", order.OrderItems.Select(item =>
                $"<tr><td style='padding:8px;border-bottom:1px solid #444;'>{EmailTemplates.Encode(item.ProductName)}</td>" +
                $"<td style='padding:8px;text-align:center;'>{item.Quantity}</td>" +
                $"<td style='padding:8px;text-align:right;'>{item.UnitPrice * item.Quantity:F2} €</td></tr>"));

            var summary = $"""
                <p><strong>Номер на поръчката:</strong> {EmailTemplates.Encode(order.OrderNumber)}</p>
                <p><strong>Статус:</strong> Очаква потвърждение</p>
                <table style="width:100%;border-collapse:collapse;color:#ffffff;">
                    <thead><tr><th align="left">Продукт</th><th>Брой</th><th align="right">Сума</th></tr></thead>
                    <tbody>{items}</tbody>
                </table>
                <p style="color:#ff6a00;font-size:20px;"><strong>Общо: {order.TotalAmount:F2} €</strong></p>
                <p><strong>Адрес за доставка:</strong> {EmailTemplates.Encode(order.DeliveryAddress)}</p>
                """;

            var customerMessage = EmailTemplates.Create(
                "Благодарим Ви за поръчката!",
                $"<p>Здравейте, {EmailTemplates.Encode(order.CustomerName)}!</p>" +
                "<p>Вашата поръчка е получена успешно.</p>" + summary);

            var adminMessage = EmailTemplates.Create(
                "Нова поръчка",
                $"<p><strong>Клиент:</strong> {EmailTemplates.Encode(order.CustomerName)}</p>" +
                $"<p><strong>Имейл:</strong> {EmailTemplates.Encode(order.Email)}</p>" +
                $"<p><strong>Телефон:</strong> {EmailTemplates.Encode(order.Phone)}</p>" +
                summary +
                $"<p><strong>Бележки:</strong> {EmailTemplates.Encode(order.Notes)}</p>");

            await Task.WhenAll(
                emailService.TrySendEmailAsync(order.Email,
                    $"Колев Метал - поръчка {order.OrderNumber}", customerMessage),
                emailService.NotifyAdminAsync(
                    $"Колев Метал - нова поръчка {order.OrderNumber}", adminMessage));
        }


        // Generate unique order number
        private string GenerateOrderNumber()
        {
            return $"KM-{DateTime.UtcNow:yyyyMMdd}-" +
                   Guid.NewGuid()
                       .ToString("N")
                       .ToUpperInvariant();
        }
    }
}