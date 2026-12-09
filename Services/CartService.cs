using System.Security.Claims;
using System.Text.Json;
using KolevMetal.Data;
using KolevMetal.Entities;
using KolevMetal.ViewModels.Cart;
using Microsoft.EntityFrameworkCore;

namespace KolevMetal.Services
{
    public class CartService
    {
        private readonly ApplicationDbContext context;
        private readonly IHttpContextAccessor httpContextAccessor;

        private const string GuestCartKey = "GuestShoppingCart";

        public CartService(
            ApplicationDbContext context,
            IHttpContextAccessor httpContextAccessor)
        {
            this.context = context;
            this.httpContextAccessor = httpContextAccessor;
        }

        private HttpContext HttpContext =>
            httpContextAccessor.HttpContext
            ?? throw new InvalidOperationException(
                "HTTP context is unavailable.");

        private string? UserId =>
            HttpContext.User.Identity?.IsAuthenticated == true
                ? HttpContext.User.FindFirstValue(
                    ClaimTypes.NameIdentifier)
                : null;


        public async Task<CartViewModel> GetCartAsync()
        {
            var userId = UserId;

            if (userId == null)
            {
                return GetGuestCart();
            }

            var items = await context.ShoppingCartItems
                .AsNoTracking()
                .Where(c => c.UserId == userId)
                .Select(c => new CartItemViewModel
                {
                    ProductId = c.ProductId,

                    Name = c.Product.Name,

                    Price = c.Product.Price,

                    CategoryName = c.Product.Category.Name,

                    Quantity = c.Quantity,

                    ImageUrl = c.Product.Images
                        .OrderByDescending(i => i.IsMain)
                        .ThenBy(i => i.SortOrder)
                        .Select(i => i.ImagePath)
                        .FirstOrDefault()
                })
                .ToListAsync();

            return new CartViewModel
            {
                Items = items
            };
        }


        public async Task<bool> AddAsync(
            CartItemViewModel product,
            int quantity)
        {
            var userId = UserId;

            if (quantity < 1 || quantity > 999)
            {
                return false;
            }

            if (userId == null)
            {
                var cart = GetGuestCart();

                var existingItem = cart.Items
                    .FirstOrDefault(i =>
                        i.ProductId == product.ProductId);

                if (existingItem != null)
                {
                    if (existingItem.Quantity + quantity > 999)
                    {
                        return false;
                    }

                    existingItem.Quantity += quantity;
                    existingItem.Price = product.Price;
                }
                else
                {
                    product.Quantity = quantity;

                    cart.Items.Add(product);
                }

                SaveGuestCart(cart);

                return true;
            }

            await using var transaction =
                await context.Database.BeginTransactionAsync(
                    System.Data.IsolationLevel.Serializable);

            var item = await context.ShoppingCartItems
                .FirstOrDefaultAsync(c =>
                    c.UserId == userId &&
                    c.ProductId == product.ProductId);

            if (item != null)
            {
                if (item.Quantity + quantity > 999)
                {
                    return false;
                }

                item.Quantity += quantity;
            }
            else
            {
                context.ShoppingCartItems.Add(
                    new ShoppingCartItem
                    {
                        UserId = userId,
                        ProductId = product.ProductId,
                        Quantity = quantity
                    });
            }

            await context.SaveChangesAsync();

            await transaction.CommitAsync();

            return true;
        }


        public async Task UpdateAsync(
            int productId,
            int quantity)
        {
            if (quantity < 1 || quantity > 999)
            {
                return;
            }

            var userId = UserId;

            if (userId == null)
            {
                var cart = GetGuestCart();

                var item = cart.Items.FirstOrDefault(
                    i => i.ProductId == productId);

                if (item != null)
                {
                    item.Quantity = quantity;

                    SaveGuestCart(cart);
                }

                return;
            }

            await context.ShoppingCartItems
                .Where(c =>
                    c.UserId == userId &&
                    c.ProductId == productId)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(c => c.Quantity, quantity));
        }


        public async Task RemoveAsync(int productId)
        {
            var userId = UserId;

            if (userId == null)
            {
                var cart = GetGuestCart();

                cart.Items.RemoveAll(
                    i => i.ProductId == productId);

                SaveGuestCart(cart);

                return;
            }

            await context.ShoppingCartItems
                .Where(c =>
                    c.UserId == userId &&
                    c.ProductId == productId)
                .ExecuteDeleteAsync();
        }


        public async Task ClearAsync()
        {
            var userId = UserId;

            if (userId == null)
            {
                HttpContext.Session.Remove(GuestCartKey);

                return;
            }

            await context.ShoppingCartItems
                .Where(c => c.UserId == userId)
                .ExecuteDeleteAsync();
        }


        public void RefreshGuestCart(CartViewModel cart)
        {
            if (UserId == null)
            {
                SaveGuestCart(cart);
            }
        }


        private CartViewModel GetGuestCart()
        {
            var json = HttpContext.Session
                .GetString(GuestCartKey);

            if (string.IsNullOrEmpty(json))
            {
                return new CartViewModel();
            }

            return JsonSerializer
                .Deserialize<CartViewModel>(json)
                ?? new CartViewModel();
        }


        private void SaveGuestCart(CartViewModel cart)
        {
            HttpContext.Session.SetString(
                GuestCartKey,
                JsonSerializer.Serialize(cart));
        }
    }
}