using KolevMetal.Areas.Admin.ViewModels;
using KolevMetal.Data;
using KolevMetal.Entities.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace KolevMetal.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class DashboardController : Controller
    {
        private readonly ApplicationDbContext context;

        public DashboardController(ApplicationDbContext context)
        {
            this.context = context;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var model = new DashboardViewModel
            {
                ProductsCount = await context.Products
                    .CountAsync(),

                CategoriesCount = await context.Categories
                    .CountAsync(),

                OrdersCount = await context.Orders
                    .CountAsync(),

                PendingOrdersCount = await context.Orders
                    .CountAsync(o =>
                        o.Status == OrderStatus.Pending),

                InquiriesCount = await context.Inquiries
                    .CountAsync(),

                NewInquiriesCount = await context.Inquiries
                    .CountAsync(i =>
                        i.Status == InquiryStatus.New),

                UsersCount = await context.Users
                    .CountAsync(),

                UnreadMessagesCount = await context.ContactMessages
                    .CountAsync(m => !m.IsRead),

                CompletedOrdersAmount = await context.Orders
                    .Where(o =>
                        o.Status == OrderStatus.Completed)
                    .SumAsync(o => (decimal?)o.TotalAmount) ?? 0,

                RecentOrders = await context.Orders
                    .AsNoTracking()
                    .OrderByDescending(o => o.CreatedOn)
                    .Take(5)
                    .Select(o => new DashboardOrderViewModel
                    {
                        Id = o.Id,

                        OrderNumber = o.OrderNumber,

                        CustomerName = o.CustomerName,

                        TotalAmount = o.TotalAmount,

                        CreatedOn = o.CreatedOn,

                        Status = o.Status
                    })
                    .ToListAsync(),

                RecentInquiries = await context.Inquiries
                    .AsNoTracking()
                    .OrderByDescending(i => i.CreatedOn)
                    .Take(5)
                    .Select(i => new DashboardInquiryViewModel
                    {
                        Id = i.Id,

                        Subject = i.Subject,

                        CustomerName = i.Name,

                        ServiceName = i.Service.Name,

                        CreatedOn = i.CreatedOn,

                        Status = i.Status
                    })
                    .ToListAsync()
            };

            return View(model);
        }
    }
}