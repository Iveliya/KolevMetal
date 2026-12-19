using System.Data;
using KolevMetal.Data;
using KolevMetal.Entities.Enums;
using KolevMetal.Areas.Admin.ViewModels.Order;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace KolevMetal.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class OrderController : Controller
    {
        private readonly ApplicationDbContext context;

        public OrderController(ApplicationDbContext context)
        {
            this.context = context;
        }

        // =========================================
        // INDEX - SEARCH, FILTER, SORT, STATISTICS
        // =========================================

        [HttpGet]
        public async Task<IActionResult> Index(
            string? searchTerm,
            string status = "all",
            string sort = "newest",
            DateTime? dateFrom = null,
            DateTime? dateTo = null)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest();
            }

            var query = context.Orders
                .AsNoTracking()
                .AsQueryable();

            // Search

            if (!string.IsNullOrWhiteSpace(searchTerm))
            {
                searchTerm = searchTerm.Trim();

                query = query.Where(o =>
                    o.OrderNumber.Contains(searchTerm) ||
                    o.CustomerName.Contains(searchTerm) ||
                    o.Email.Contains(searchTerm) ||
                    o.Phone.Contains(searchTerm));
            }

            // Status filter

            if (status != "all")
            {
                if (Enum.TryParse<OrderStatus>(
                    status, true, out var selectedStatus)
                    && Enum.IsDefined(selectedStatus))
                {
                    query = query.Where(o =>
                        o.Status == selectedStatus);
                }
                else
                {
                    status = "all";
                }
            }

            // Date filters - UTC

            if (dateFrom.HasValue)
            {
                var from = dateFrom.Value.Date;

                query = query.Where(o =>
                    o.CreatedOn >= from);
            }

            if (dateTo.HasValue)
            {
                if (dateTo.Value.Date == DateTime.MaxValue.Date)
                {
                    return BadRequest();
                }

                var to = dateTo.Value.Date.AddDays(1);

                query = query.Where(o =>
                    o.CreatedOn < to);
            }

            if (dateFrom.HasValue && dateTo.HasValue &&
                dateFrom.Value.Date > dateTo.Value.Date)
            {
                TempData["ErrorMessage"] =
                    "Началната дата не може да бъде след крайната.";
            }

            // Sorting

            query = sort switch
            {
                "oldest" =>
                    query.OrderBy(o => o.CreatedOn),

                "amount_asc" =>
                    query.OrderBy(o => o.TotalAmount),

                "amount_desc" =>
                    query.OrderByDescending(o => o.TotalAmount),

                "customer_asc" =>
                    query.OrderBy(o => o.CustomerName),

                _ =>
                    query.OrderByDescending(o => o.CreatedOn)
            };

            var orders = await query
                .Select(o => new OrderListItemViewModel
                {
                    Id = o.Id,

                    OrderNumber = o.OrderNumber,

                    CustomerName = o.CustomerName,

                    Email = o.Email,

                    Phone = o.Phone,

                    TotalAmount = o.TotalAmount,

                    Status = o.Status,

                    CreatedOn = o.CreatedOn,

                    TotalQuantity = o.OrderItems
                        .Sum(i => i.Quantity),

                    IsRegisteredCustomer = o.UserId != null
                })
                .ToListAsync();

            // Global statistics

            var statistics = await context.Orders
                .AsNoTracking()
                .GroupBy(o => o.Status)
                .Select(g => new
                {
                    Status = g.Key,
                    Count = g.Count(),
                    Amount = g.Sum(o => o.TotalAmount)
                })
                .ToListAsync();

            var model = new OrderIndexViewModel
            {
                Orders = orders,

                Statuses = GetStatuses(),

                SearchTerm = searchTerm,

                Status = status,

                Sort = sort,

                DateFrom = dateFrom,

                DateTo = dateTo,

                TotalOrders = statistics.Sum(s => s.Count),

                PendingOrders = statistics
                    .Where(s => s.Status == OrderStatus.Pending)
                    .Sum(s => s.Count),

                ConfirmedOrders = statistics
                    .Where(s => s.Status == OrderStatus.Confirmed)
                    .Sum(s => s.Count),

                ProcessingOrders = statistics
                    .Where(s => s.Status == OrderStatus.Processing)
                    .Sum(s => s.Count),

                CompletedOrders = statistics
                    .Where(s => s.Status == OrderStatus.Completed)
                    .Sum(s => s.Count),

                CancelledOrders = statistics
                    .Where(s => s.Status == OrderStatus.Cancelled)
                    .Sum(s => s.Count),

                CompletedRevenue = statistics
                    .Where(s => s.Status == OrderStatus.Completed)
                    .Sum(s => s.Amount)
            };

            return View(model);
        }


        // =========================================
        // ORDER DETAILS
        // =========================================

        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var model = await context.Orders
                .AsNoTracking()
                .Where(o => o.Id == id)
                .Select(o => new OrderDetailsViewModel
                {
                    Id = o.Id,

                    OrderNumber = o.OrderNumber,

                    UserId = o.UserId,

                    CustomerName = o.CustomerName,

                    Email = o.Email,

                    Phone = o.Phone,

                    DeliveryAddress = o.DeliveryAddress,

                    Notes = o.Notes,

                    TotalAmount = o.TotalAmount,

                    Status = o.Status,

                    CreatedOn = o.CreatedOn,

                    Items = o.OrderItems
                        .OrderBy(i => i.Id)
                        .Select(i => new OrderItemViewModel
                        {
                            ProductId = i.ProductId,

                            ProductName = i.ProductName,

                            Quantity = i.Quantity,

                            UnitPrice = i.UnitPrice,

                            ImageUrl = i.Product.Images
                                .OrderByDescending(img => img.IsMain)
                                .ThenBy(img => img.SortOrder)
                                .Select(img => img.ImagePath)
                                .FirstOrDefault()
                        })
                        .ToList()
                })
                .FirstOrDefaultAsync();

            if (model == null)
            {
                return NotFound();
            }

            model.AvailableStatuses =
                GetAvailableStatuses(model.Status);

            return View(model);
        }


        // =========================================
        // CHANGE ORDER STATUS
        // =========================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangeStatus(
            int id,
            OrderStatus newStatus,
            OrderStatus expectedStatus)
        {
            if (!ModelState.IsValid ||
                !Enum.IsDefined(newStatus) ||
                !Enum.IsDefined(expectedStatus))
            {
                return BadRequest();
            }

            await using var transaction =
                await context.Database.BeginTransactionAsync(
                    IsolationLevel.Serializable);

            try
            {
                var order = await context.Orders
                    .Include(o => o.OrderItems)
                    .FirstOrDefaultAsync(o => o.Id == id);

                if (order == null)
                {
                    return NotFound();
                }

                // Prevent changes from an outdated page

                if (order.Status != expectedStatus)
                {
                    TempData["ErrorMessage"] =
                        "Статусът вече е променен. " +
                        "Прегледайте актуалната поръчка.";

                    return RedirectToAction(
                        nameof(Details),
                        new { id });
                }

                // Validate status transition

                if (!IsValidTransition(
                    order.Status, newStatus))
                {
                    TempData["ErrorMessage"] =
                        "Избраната промяна на статуса " +
                        "не е позволена.";

                    return RedirectToAction(
                        nameof(Details),
                        new { id });
                }

                // Restore stock when cancelling

                if (newStatus == OrderStatus.Cancelled)
                {
                    var quantities = order.OrderItems
                        .GroupBy(i => i.ProductId)
                        .Select(g => new
                        {
                            ProductId = g.Key,
                            Quantity = g.Sum(i => i.Quantity)
                        })
                        .OrderBy(i => i.ProductId)
                        .ToList();

                    foreach (var item in quantities)
                    {
                        if (item.Quantity <= 0)
                        {
                            await transaction.RollbackAsync();

                            TempData["ErrorMessage"] =
                                "Невалидно количество в поръчката.";

                            return RedirectToAction(
                                nameof(Details),
                                new { id });
                        }

                        var updatedRows = await context.Products
                            .Where(p => p.Id == item.ProductId)
                            .ExecuteUpdateAsync(setters => setters
                                .SetProperty(
                                    p => p.StockQuantity,
                                    p => p.StockQuantity + item.Quantity)
                                .SetProperty(
                                    p => p.UpdatedOn,
                                    DateTime.UtcNow));

                        if (updatedRows != 1)
                        {
                            await transaction.RollbackAsync();

                            TempData["ErrorMessage"] =
                                "Наличностите не могат да бъдат " +
                                "възстановени.";

                            return RedirectToAction(
                                nameof(Details),
                                new { id });
                        }
                    }
                }

                order.Status = newStatus;

                await context.SaveChangesAsync();

                await transaction.CommitAsync();

                TempData["SuccessMessage"] =
                    newStatus == OrderStatus.Cancelled
                    ? "Поръчката е анулирана успешно. " +
                      "Наличностите са възстановени."
                    : "Статусът на поръчката е променен успешно.";
            }
            catch (Exception ex) when (
                ex is DbUpdateException ||
                ex is System.Data.Common.DbException)
            {
                await transaction.RollbackAsync();

                TempData["ErrorMessage"] =
                    "Промяната не беше записана. " +
                    "Обновете страницата и опитайте отново.";
            }

            return RedirectToAction(
                nameof(Details),
                new { id });
        }


        // =========================================
        // VALID STATUS TRANSITIONS
        // =========================================

        private static bool IsValidTransition(
            OrderStatus currentStatus,
            OrderStatus newStatus)
        {
            return currentStatus switch
            {
                OrderStatus.Pending =>
                    newStatus == OrderStatus.Confirmed ||
                    newStatus == OrderStatus.Cancelled,

                OrderStatus.Confirmed =>
                    newStatus == OrderStatus.Processing ||
                    newStatus == OrderStatus.Cancelled,

                OrderStatus.Processing =>
                    newStatus == OrderStatus.Completed ||
                    newStatus == OrderStatus.Cancelled,

                _ => false
            };
        }


        // =========================================
        // AVAILABLE STATUSES
        // =========================================

        private static List<SelectListItem>
            GetAvailableStatuses(OrderStatus currentStatus)
        {
            return Enum.GetValues<OrderStatus>()
                .Where(status =>
                    IsValidTransition(currentStatus, status))
                .Select(status => new SelectListItem
                {
                    Value = status.ToString(),

                    Text = GetStatusName(status)
                })
                .ToList();
        }


        // =========================================
        // ALL STATUSES
        // =========================================

        private static List<SelectListItem> GetStatuses()
        {
            var statuses = new List<SelectListItem>
            {
                new SelectListItem
                {
                    Value = "all",
                    Text = "Всички статуси"
                }
            };

            statuses.AddRange(
                Enum.GetValues<OrderStatus>()
                    .Select(status => new SelectListItem
                    {
                        Value = status.ToString(),

                        Text = GetStatusName(status)
                    }));

            return statuses;
        }


        // =========================================
        // BULGARIAN STATUS NAMES
        // =========================================

        public static string GetStatusName(OrderStatus status)
        {
            return status switch
            {
                OrderStatus.Pending => "Нова",

                OrderStatus.Confirmed => "Потвърдена",

                OrderStatus.Processing => "В обработка",

                OrderStatus.Completed => "Завършена",

                OrderStatus.Cancelled => "Анулирана",

                _ => "Неизвестен статус"
            };
        }
    }
}