using KolevMetal.Data;
using KolevMetal.Entities.Enums;
using KolevMetal.Areas.Admin.ViewModels.Inquiry;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace KolevMetal.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class InquiryController : Controller
    {
        private readonly ApplicationDbContext context;
        private readonly IWebHostEnvironment environment;

        public InquiryController(
            ApplicationDbContext context,
            IWebHostEnvironment environment)
        {
            this.context = context;
            this.environment = environment;
        }

        // GET: Index
        [HttpGet]
        public async Task<IActionResult> Index(
            string? searchTerm,
            int? serviceId,
            string status = "all",
            string sort = "newest",
            DateTime? dateFrom = null,
            DateTime? dateTo = null)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest();
            }

            var query = context.Inquiries
                .AsNoTracking()
                .AsQueryable();

            // Search
            if (!string.IsNullOrWhiteSpace(searchTerm))
            {
                searchTerm = searchTerm.Trim();

                query = query.Where(i =>
                    i.Name.Contains(searchTerm) ||
                    i.Email.Contains(searchTerm) ||
                    i.Phone.Contains(searchTerm) ||
                    i.Subject.Contains(searchTerm) ||
                    (i.CompanyName != null &&
                     i.CompanyName.Contains(searchTerm)));
            }

            // Service filter
            if (serviceId.HasValue)
            {
                query = query.Where(i =>
                    i.ServiceId == serviceId.Value);
            }

            // Status filter
            if (status != "all")
            {
                if (Enum.TryParse<InquiryStatus>(
                    status, true, out var selectedStatus) &&
                    Enum.IsDefined(selectedStatus))
                {
                    query = query.Where(i =>
                        i.Status == selectedStatus);
                }
                else
                {
                    status = "all";
                }
            }

            // Date filters
            if (dateFrom.HasValue)
            {
                var from = dateFrom.Value.Date;

                query = query.Where(i =>
                    i.CreatedOn >= from);
            }

            if (dateTo.HasValue)
            {
                if (dateTo.Value.Date == DateTime.MaxValue.Date)
                {
                    return BadRequest();
                }

                var to = dateTo.Value.Date.AddDays(1);

                query = query.Where(i =>
                    i.CreatedOn < to);
            }

            if (dateFrom.HasValue &&
                dateTo.HasValue &&
                dateFrom.Value.Date > dateTo.Value.Date)
            {
                TempData["ErrorMessage"] =
                    "Началната дата не може да бъде след крайната.";
            }

            // Sorting
            query = sort switch
            {
                "oldest" => query.OrderBy(i => i.CreatedOn),

                "customer_asc" => query.OrderBy(i => i.Name),

                "service_asc" => query.OrderBy(i => i.Service.Name),

                "files_desc" => query
                    .OrderByDescending(i => i.Files.Count()),

                _ => query.OrderByDescending(i => i.CreatedOn)
            };

            var inquiries = await query
                .Select(i => new InquiryListItemViewModel
                {
                    Id = i.Id,

                    Name = i.Name,

                    Email = i.Email,

                    Phone = i.Phone,

                    Subject = i.Subject,

                    ServiceName = i.Service.Name,

                    Status = i.Status,

                    CreatedOn = i.CreatedOn,

                    FilesCount = i.Files.Count(),

                    IsRegisteredCustomer = i.UserId != null
                })
                .ToListAsync();

            // Statistics
            var statistics = await context.Inquiries
                .AsNoTracking()
                .GroupBy(i => i.Status)
                .Select(g => new
                {
                    Status = g.Key,
                    Count = g.Count()
                })
                .ToListAsync();

            var services = await context.Services
                .AsNoTracking()
                .OrderBy(s => s.Name)
                .Select(s => new SelectListItem
                {
                    Value = s.Id.ToString(),
                    Text = s.Name
                })
                .ToListAsync();

            var model = new InquiryIndexViewModel
            {
                Inquiries = inquiries,

                Services = services,

                Statuses = GetStatuses(),

                SearchTerm = searchTerm,

                ServiceId = serviceId,

                Status = status,

                Sort = sort,

                DateFrom = dateFrom,

                DateTo = dateTo,

                TotalInquiries = statistics
                    .Sum(s => s.Count),

                NewInquiries = statistics
                    .Where(s => s.Status == InquiryStatus.New)
                    .Sum(s => s.Count),

                InProgressInquiries = statistics
                    .Where(s => s.Status == InquiryStatus.InProgress)
                    .Sum(s => s.Count),

                AnsweredInquiries = statistics
                    .Where(s => s.Status == InquiryStatus.Answered)
                    .Sum(s => s.Count),

                ClosedInquiries = statistics
                    .Where(s => s.Status == InquiryStatus.Closed)
                    .Sum(s => s.Count),

                TotalFiles = await context.InquiryFiles.CountAsync()
            };

            return View(model);
        }

        // GET: Details
        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var model = await context.Inquiries
                .AsNoTracking()
                .Where(i => i.Id == id)
                .Select(i => new InquiryDetailsViewModel
                {
                    Id = i.Id,

                    UserId = i.UserId,

                    Name = i.Name,

                    CompanyName = i.CompanyName,

                    Email = i.Email,

                    Phone = i.Phone,

                    Subject = i.Subject,

                    Description = i.Description,

                    ServiceName = i.Service.Name,

                    Status = i.Status,

                    CreatedOn = i.CreatedOn,

                    Files = i.Files
                        .OrderBy(f => f.Id)
                        .Select(f => new InquiryFileViewModel
                        {
                            Id = f.Id,

                            OriginalFileName = f.OriginalFileName,

                            FileType = f.FileType,

                            FileSize = f.FileSize,

                            UploadedOn = f.UploadedOn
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

        // POST: ChangeStatus
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangeStatus(
            int id,
            InquiryStatus newStatus,
            InquiryStatus expectedStatus)
        {
            if (!ModelState.IsValid ||
                !Enum.IsDefined(newStatus) ||
                !Enum.IsDefined(expectedStatus))
            {
                return BadRequest();
            }

            if (!IsValidTransition(expectedStatus, newStatus))
            {
                TempData["ErrorMessage"] =
                    "Избраната промяна на статуса не е позволена.";

                return RedirectToAction(nameof(Details), new { id });
            }

            var exists = await context.Inquiries
                .AnyAsync(i => i.Id == id);

            if (!exists)
            {
                return NotFound();
            }

            var updatedRows = await context.Inquiries
                .Where(i =>
                    i.Id == id &&
                    i.Status == expectedStatus)
                .ExecuteUpdateAsync(setters =>
                    setters.SetProperty(
                        i => i.Status,
                        newStatus));

            if (updatedRows == 0)
            {
                TempData["ErrorMessage"] =
                    "Статусът вече е променен. " +
                    "Прегледайте актуалното запитване.";
            }
            else
            {
                TempData["SuccessMessage"] =
                    "Статусът на запитването е променен успешно.";
            }

            return RedirectToAction(nameof(Details), new { id });
        }

        // GET: DownloadFile
        [HttpGet]
        public async Task<IActionResult> DownloadFile(int id)
        {
            var file = await context.InquiryFiles
                .AsNoTracking()
                .FirstOrDefaultAsync(f => f.Id == id);

            if (file == null)
            {
                return NotFound();
            }

            var storedFileName = file.StoredFileName;

            var extension = Path.GetExtension(storedFileName);

            var allowedExtensions = new HashSet<string>(
                StringComparer.OrdinalIgnoreCase)
            {
                ".pdf",
                ".dxf",
                ".dwg",
                ".jpg",
                ".jpeg",
                ".png"
            };

            if (storedFileName.Contains('/') ||
                storedFileName.Contains('\\') ||
                !allowedExtensions.Contains(extension) ||
                !Guid.TryParseExact(
                    Path.GetFileNameWithoutExtension(storedFileName),
                    "N",
                    out _))
            {
                return NotFound();
            }

            var fullPath = Path.Combine(
                environment.ContentRootPath,
                "App_Data",
                "InquiryFiles",
                storedFileName);

            if (!System.IO.File.Exists(fullPath))
            {
                return NotFound();
            }

            Response.Headers["X-Content-Type-Options"] =
                "nosniff";

            Response.Headers["Cache-Control"] =
                "no-store";

            return PhysicalFile(
                fullPath,
                "application/octet-stream",
                file.OriginalFileName);
        }

        // Allowed status transitions
        private static bool IsValidTransition(
            InquiryStatus currentStatus,
            InquiryStatus newStatus)
        {
            return currentStatus switch
            {
                InquiryStatus.New =>
                    newStatus == InquiryStatus.InProgress,

                InquiryStatus.InProgress =>
                    newStatus == InquiryStatus.Answered,

                InquiryStatus.Answered =>
                    newStatus == InquiryStatus.Closed,

                _ => false
            };
        }

        private static List<SelectListItem> GetAvailableStatuses(
            InquiryStatus currentStatus)
        {
            return Enum.GetValues<InquiryStatus>()
                .Where(status =>
                    IsValidTransition(currentStatus, status))
                .Select(status => new SelectListItem
                {
                    Value = status.ToString(),

                    Text = GetStatusName(status)
                })
                .ToList();
        }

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
                Enum.GetValues<InquiryStatus>()
                    .Select(status => new SelectListItem
                    {
                        Value = status.ToString(),

                        Text = GetStatusName(status)
                    }));

            return statuses;
        }

        public static string GetStatusName(InquiryStatus status)
        {
            return status switch
            {
                InquiryStatus.New => "Ново",

                InquiryStatus.InProgress => "В обработка",

                InquiryStatus.Answered => "Отговорено",

                InquiryStatus.Closed => "Приключено",

                _ => "Неизвестен статус"
            };
        }
    }
}