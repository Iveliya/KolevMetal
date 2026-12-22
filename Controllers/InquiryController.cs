using System.Security.Claims;
using KolevMetal.Data;
using KolevMetal.Services;
using KolevMetal.Entities;
using KolevMetal.Entities.Enums;
using KolevMetal.ViewModels.Inquiry;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace KolevMetal.Controllers
{
    public class InquiryController : Controller
    {
        private readonly ApplicationDbContext context;
        private readonly UserManager<ApplicationUser> userManager;
        private readonly IWebHostEnvironment environment;
        private readonly ILogger<InquiryController> logger;
        private readonly IEmailService emailService;

        private const int MaxFiles = 5;

        private const long MaxFileSize =
            20L * 1024 * 1024;

        private const long MaxRequestSize =
            105L * 1024 * 1024;

        private static readonly HashSet<string> AllowedExtensions =
            new(StringComparer.OrdinalIgnoreCase)
            {
                ".pdf",
                ".dxf",
                ".dwg",
                ".jpg",
                ".jpeg",
                ".png"
            };

        public InquiryController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager,
            IWebHostEnvironment environment,
            ILogger<InquiryController> logger,
            IEmailService emailService)
        {
            this.context = context;
            this.userManager = userManager;
            this.environment = environment;
            this.logger = logger;
            this.emailService = emailService;
        }


        // GET: Create
        [HttpGet]
        public async Task<IActionResult> Create(int? serviceId)
        {
            var model = new InquiryCreateViewModel
            {
                Services = await GetServicesAsync()
            };

            if (serviceId.HasValue &&
                model.Services.Any(s =>
                    s.Value == serviceId.Value.ToString()))
            {
                model.ServiceId = serviceId.Value;
            }

            if (User.Identity?.IsAuthenticated == true)
            {
                var user = await userManager.GetUserAsync(User);

                if (user != null)
                {
                    model.Name =
                        $"{user.FirstName} {user.LastName}";

                    model.CompanyName = user.CompanyName;

                    model.Email = user.Email ?? string.Empty;

                    model.Phone =
                        user.PhoneNumber ?? string.Empty;
                }
            }

            return View(model);
        }


        // POST: Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        [RequestSizeLimit(MaxRequestSize)]
        [RequestFormLimits(
            MultipartBodyLengthLimit = MaxRequestSize)]
        public async Task<IActionResult> Create(
            InquiryCreateViewModel model)
        {
            var serviceExists = await context.Services
                .AnyAsync(s =>
                    s.Id == model.ServiceId &&
                    s.IsActive);

            if (!serviceExists)
            {
                ModelState.AddModelError(
                    nameof(model.ServiceId),
                    "Изберете валидна услуга.");
            }

            ValidateFiles(model.Files);

            if (ModelState.IsValid &&
                model.Description.Trim().Length < 10)
            {
                ModelState.AddModelError(
                    nameof(model.Description),
                    "Описанието трябва да съдържа поне 10 символа.");
            }

            if (!ModelState.IsValid)
            {
                model.Services = await GetServicesAsync();

                return View(model);
            }

            var inquiry = new Inquiry
            {
                UserId = User.FindFirstValue(
                    ClaimTypes.NameIdentifier),

                Name = model.Name.Trim(),

                CompanyName = model.CompanyName?.Trim(),

                Email = model.Email.Trim(),

                Phone = model.Phone.Trim(),

                ServiceId = model.ServiceId,

                Subject = model.Subject.Trim(),

                Description = model.Description.Trim(),

                Status = InquiryStatus.New,

                CreatedOn = DateTime.UtcNow
            };

            var savedFiles = new List<string>();

            try
            {
                if (model.Files.Any())
                {
                    var uploadFolder = GetUploadFolder();

                    Directory.CreateDirectory(uploadFolder);

                    foreach (var file in model.Files)
                    {
                        var originalName =
                            GetOriginalFileName(file.FileName);

                        var extension = Path
                            .GetExtension(originalName)
                            .ToLowerInvariant();

                        var storedFileName =
                            Guid.NewGuid().ToString("N") +
                            extension;

                        var fullPath = Path.Combine(
                            uploadFolder,
                            storedFileName);

                        using (var stream = new FileStream(
                            fullPath,
                            FileMode.CreateNew))
                        {
                            savedFiles.Add(fullPath);

                            await file.CopyToAsync(stream);
                        }

                        inquiry.Files.Add(new InquiryFile
                        {
                            OriginalFileName = originalName,

                            StoredFileName = storedFileName,

                            FilePath = storedFileName,

                            FileType = extension,

                            FileSize = file.Length,

                            UploadedOn = DateTime.UtcNow
                        });
                    }
                }

                context.Inquiries.Add(inquiry);

                await context.SaveChangesAsync();
            }
            catch (Exception ex)
            {
                foreach (var path in savedFiles)
                {
                    try
                    {
                        if (System.IO.File.Exists(path))
                        {
                            System.IO.File.Delete(path);
                        }
                    }
                    catch (Exception cleanupException)
                    {
                        logger.LogError(
                            cleanupException,
                            "Could not delete inquiry file.");
                    }
                }

                logger.LogError(
                    ex,
                    "Could not save inquiry.");

                ModelState.AddModelError(
                    string.Empty,
                    "Възникна грешка при изпращането. " +
                    "Моля, опитайте отново.");

                model.Services = await GetServicesAsync();

                return View(model);
            }

            // Notify the company after the inquiry has been saved.
            var emailContent = $"""
                <p>Получено е ново запитване от сайта.</p>
                <p><strong>Номер:</strong> KM-INQ-{inquiry.Id:D6}</p>
                <p><strong>Клиент:</strong> {EmailTemplates.Encode(inquiry.Name)}</p>
                <p><strong>Фирма:</strong> {EmailTemplates.Encode(inquiry.CompanyName)}</p>
                <p><strong>Имейл:</strong> {EmailTemplates.Encode(inquiry.Email)}</p>
                <p><strong>Телефон:</strong> {EmailTemplates.Encode(inquiry.Phone)}</p>
                <p><strong>Относно:</strong> {EmailTemplates.Encode(inquiry.Subject)}</p>
                <p><strong>Описание:</strong></p>
                <div style="white-space:pre-wrap;overflow-wrap:anywhere;">{EmailTemplates.Encode(inquiry.Description)}</div>
                <p><strong>Прикачени файлове:</strong> {inquiry.Files.Count}</p>
                <p>Прегледайте запитването, избраната услуга и файловете в административния панел.</p>
                """;

            await emailService.NotifyAdminAsync(
                $"Колев Метал - ново запитване KM-INQ-{inquiry.Id:D6}",
                EmailTemplates.Create("Ново запитване", emailContent));

            TempData["InquiryNumber"] =
                $"KM-INQ-{inquiry.Id:D6}";

            return RedirectToAction(nameof(Success));
        }


        // GET: Success
        [HttpGet]
        public IActionResult Success()
        {
            if (TempData.Peek("InquiryNumber") == null)
            {
                return RedirectToAction(nameof(Create));
            }

            return View();
        }


        // GET: MyInquiries
        [Authorize]
        [HttpGet]
        public async Task<IActionResult> MyInquiries()
        {
            var userId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(userId))
            {
                return Challenge();
            }

            var inquiries = await context.Inquiries
                .AsNoTracking()
                .Where(i => i.UserId == userId)
                .OrderByDescending(i => i.CreatedOn)
                .Select(i => new InquiryListViewModel
                {
                    Id = i.Id,

                    Subject = i.Subject,

                    ServiceName = i.Service.Name,

                    Status = i.Status,

                    CreatedOn = i.CreatedOn,

                    FilesCount = i.Files.Count()
                })
                .ToListAsync();

            return View(inquiries);
        }


        // GET: Details
        [Authorize]
        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var userId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(userId))
            {
                return Challenge();
            }

            var inquiry = await context.Inquiries
                .AsNoTracking()
                .Where(i =>
                    i.Id == id &&
                    i.UserId == userId)
                .Select(i => new InquiryDetailsViewModel
                {
                    Id = i.Id,

                    Subject = i.Subject,

                    ServiceName = i.Service.Name,

                    Status = i.Status,

                    CreatedOn = i.CreatedOn,

                    Name = i.Name,

                    CompanyName = i.CompanyName,

                    Email = i.Email,

                    Phone = i.Phone,

                    Description = i.Description,

                    FilesCount = i.Files.Count(),

                    Files = i.Files
                        .Select(f => new InquiryFileViewModel
                        {
                            Id = f.Id,

                            OriginalFileName =
                                f.OriginalFileName,

                            FileSize = f.FileSize
                        })
                        .ToList()
                })
                .FirstOrDefaultAsync();

            if (inquiry == null)
            {
                return NotFound();
            }

            return View(inquiry);
        }


        // GET: DownloadFile
        [Authorize]
        [HttpGet]
        public async Task<IActionResult> DownloadFile(int id)
        {
            var userId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(userId))
            {
                return Challenge();
            }

            var file = await context.InquiryFiles
                .AsNoTracking()
                .Where(f =>
                    f.Id == id &&
                    f.Inquiry.UserId == userId)
                .FirstOrDefaultAsync();

            if (file == null)
            {
                return NotFound();
            }

            var fullPath = Path.Combine(
                GetUploadFolder(),
                Path.GetFileName(file.StoredFileName));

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


        // Load active services
        private async Task<List<SelectListItem>>
            GetServicesAsync()
        {
            return await context.Services
                .AsNoTracking()
                .Where(s => s.IsActive)
                .OrderBy(s => s.Name)
                .Select(s => new SelectListItem
                {
                    Value = s.Id.ToString(),

                    Text = s.Name
                })
                .ToListAsync();
        }


        // Private storage folder
        private string GetUploadFolder()
        {
            return Path.Combine(
                environment.ContentRootPath,
                "App_Data",
                "InquiryFiles");
        }


        private static string GetOriginalFileName(
            string fileName)
        {
            return Path.GetFileName(
                fileName.Replace('\\', '/'));
        }


        // Validate uploaded files
        private void ValidateFiles(List<IFormFile> files)
        {
            if (files.Count > MaxFiles)
            {
                ModelState.AddModelError(
                    "Files",
                    "Можете да прикачите максимум 5 файла.");

                return;
            }

            foreach (var file in files)
            {
                var fileName =
                    GetOriginalFileName(file.FileName);

                var extension =
                    Path.GetExtension(fileName);

                if (string.IsNullOrWhiteSpace(fileName) ||
                    fileName.Length > 255 ||
                    fileName.Any(char.IsControl))
                {
                    ModelState.AddModelError(
                        "Files",
                        "Невалидно име на файл.");

                    continue;
                }

                if (!AllowedExtensions.Contains(extension))
                {
                    ModelState.AddModelError(
                        "Files",
                        $"Файлът „{fileName}“ е с неподдържан формат.");
                }

                if (file.Length == 0)
                {
                    ModelState.AddModelError(
                        "Files",
                        $"Файлът „{fileName}“ е празен.");
                }

                if (file.Length > MaxFileSize)
                {
                    ModelState.AddModelError(
                        "Files",
                        $"Файлът „{fileName}“ надвишава 20 MB.");
                }
            }
        }
    }
}