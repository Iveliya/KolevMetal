using KolevMetal.Data;
using KolevMetal.Entities;
using KolevMetal.Areas.Admin.ViewModels.Gallery;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace KolevMetal.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class GalleryController : Controller
    {
        private readonly ApplicationDbContext context;
        private readonly IWebHostEnvironment environment;
        private readonly ILogger<GalleryController> logger;

        private const int MaxFiles = 10;
        private const long MaxFileSize = 5L * 1024 * 1024;
        private const long MaxRequestSize = 55L * 1024 * 1024;

        private const string UploadPath = "/uploads/gallery/";

        public GalleryController(
            ApplicationDbContext context,
            IWebHostEnvironment environment,
            ILogger<GalleryController> logger)
        {
            this.context = context;
            this.environment = environment;
            this.logger = logger;
        }

        // GET: Index
        [HttpGet]
        public async Task<IActionResult> Index(
            string? searchTerm,
            string? category,
            string status = "all",
            string sort = "position")
        {
            var query = context.GalleryImages
                .AsNoTracking()
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(searchTerm))
            {
                searchTerm = searchTerm.Trim();

                query = query.Where(g =>
                    g.Title.Contains(searchTerm) ||
                    g.Category.Contains(searchTerm) ||
                    (g.Description != null &&
                     g.Description.Contains(searchTerm)));
            }

            if (!string.IsNullOrWhiteSpace(category))
            {
                query = query.Where(g =>
                    g.Category == category);
            }

            query = status switch
            {
                "active" => query.Where(g => g.IsActive),

                "inactive" => query.Where(g => !g.IsActive),

                _ => query
            };

            query = sort switch
            {
                "newest" => query
                    .OrderByDescending(g => g.CreatedOn),

                "oldest" => query
                    .OrderBy(g => g.CreatedOn),

                "title_asc" => query
                    .OrderBy(g => g.Title),

                "category_asc" => query
                    .OrderBy(g => g.Category),

                _ => query
                    .OrderBy(g => g.SortOrder)
                    .ThenByDescending(g => g.CreatedOn)
            };

            var images = await query
                .Select(g => new GalleryListItemViewModel
                {
                    Id = g.Id,
                    Title = g.Title,
                    Description = g.Description,
                    Category = g.Category,
                    ImagePath = g.ImagePath,
                    SortOrder = g.SortOrder,
                    IsActive = g.IsActive,
                    CreatedOn = g.CreatedOn
                })
                .ToListAsync();

            var categories = await GetCategoriesAsync();

            var model = new GalleryIndexViewModel
            {
                Images = images,

                Categories = categories
                    .Select(c => new SelectListItem
                    {
                        Value = c,
                        Text = c
                    })
                    .ToList(),

                SearchTerm = searchTerm,
                Category = category,
                Status = status,
                Sort = sort,

                TotalImages = await context.GalleryImages
                    .CountAsync(),

                ActiveImages = await context.GalleryImages
                    .CountAsync(g => g.IsActive),

                InactiveImages = await context.GalleryImages
                    .CountAsync(g => !g.IsActive),

                TotalCategories = categories.Count
            };

            return View(model);
        }

        // GET: Create
        [HttpGet]
        public async Task<IActionResult> Create()
        {
            var model = new GalleryFormViewModel
            {
                ExistingCategories = await GetCategoriesAsync(),

                SortOrder = 0,

                IsActive = true
            };

            return View(model);
        }

        // POST: Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        [RequestSizeLimit(MaxRequestSize)]
        [RequestFormLimits(
            MultipartBodyLengthLimit = MaxRequestSize)]
        public async Task<IActionResult> Create(
            GalleryFormViewModel model)
        {
            await ValidateFilesAsync(model.Files, true, MaxFiles);

            if (!ModelState.IsValid)
            {
                model.ExistingCategories =
                    await GetCategoriesAsync();

                return View(model);
            }

            var savedPaths = new List<string>();

            try
            {
                for (int i = 0; i < model.Files.Count; i++)
                {
                    var imagePath = await SaveImageAsync(
                        model.Files[i]);

                    savedPaths.Add(imagePath);

                    var image = new GalleryImage
                    {
                        Title = model.Title.Trim(),

                        Description = model.Description?.Trim(),

                        Category = model.Category.Trim(),

                        ImagePath = imagePath,

                        SortOrder = model.SortOrder + i,

                        IsActive = model.IsActive,

                        CreatedOn = DateTime.UtcNow
                    };

                    context.GalleryImages.Add(image);
                }

                await context.SaveChangesAsync();
            }
            catch (Exception ex)
            {
                foreach (var path in savedPaths)
                {
                    DeleteImageFile(path);
                }

                logger.LogError(
                    ex, "Could not create gallery images.");

                ModelState.AddModelError(
                    string.Empty,
                    "Възникна грешка при качването на снимките.");

                model.ExistingCategories =
                    await GetCategoriesAsync();

                return View(model);
            }

            TempData["SuccessMessage"] =
                $"Успешно добавени снимки: {model.Files.Count}.";

            return RedirectToAction(nameof(Index));
        }

        // GET: Edit
        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var image = await context.GalleryImages
                .AsNoTracking()
                .FirstOrDefaultAsync(g => g.Id == id);

            if (image == null)
            {
                return NotFound();
            }

            var model = new GalleryFormViewModel
            {
                Id = image.Id,
                Title = image.Title,
                Description = image.Description,
                Category = image.Category,
                SortOrder = image.SortOrder,
                IsActive = image.IsActive,
                ExistingImagePath = image.ImagePath,

                ExistingCategories = await GetCategoriesAsync()
            };

            return View(model);
        }

        // POST: Edit
        [HttpPost]
        [ValidateAntiForgeryToken]
        [RequestSizeLimit(MaxRequestSize)]
        [RequestFormLimits(
            MultipartBodyLengthLimit = MaxRequestSize)]
        public async Task<IActionResult> Edit(
            int id,
            GalleryFormViewModel model)
        {
            if (id != model.Id)
            {
                return BadRequest();
            }

            var image = await context.GalleryImages
                .FirstOrDefaultAsync(g => g.Id == id);

            if (image == null)
            {
                return NotFound();
            }

            model.ExistingImagePath = image.ImagePath;

            await ValidateFilesAsync(model.Files, false, 1);

            if (!ModelState.IsValid)
            {
                model.ExistingCategories =
                    await GetCategoriesAsync();

                return View(model);
            }

            var oldPath = image.ImagePath;
            string? newPath = null;

            try
            {
                if (model.Files.Any())
                {
                    newPath = await SaveImageAsync(
                        model.Files[0]);

                    image.ImagePath = newPath;
                }

                image.Title = model.Title.Trim();

                image.Description = model.Description?.Trim();

                image.Category = model.Category.Trim();

                image.SortOrder = model.SortOrder;

                image.IsActive = model.IsActive;

                await context.SaveChangesAsync();
            }
            catch (Exception ex)
            {
                if (newPath != null)
                {
                    DeleteImageFile(newPath);
                }

                logger.LogError(
                    ex, "Could not edit gallery image.");

                ModelState.AddModelError(
                    string.Empty,
                    "Промените не бяха записани.");

                model.ExistingCategories =
                    await GetCategoriesAsync();

                return View(model);
            }

            if (newPath != null)
            {
                await DeleteIfUnusedAsync(oldPath);
            }

            TempData["SuccessMessage"] =
                "Снимката е редактирана успешно.";

            return RedirectToAction(nameof(Index));
        }

        // POST: ToggleStatus
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleStatus(int id)
        {
            var updatedRows = await context.GalleryImages
                .Where(g => g.Id == id)
                .ExecuteUpdateAsync(setters =>
                    setters.SetProperty(
                        g => g.IsActive,
                        g => !g.IsActive));

            if (updatedRows == 0)
            {
                return NotFound();
            }

            TempData["SuccessMessage"] =
                "Статусът на снимката е променен.";

            return RedirectToAction(nameof(Index));
        }

        // POST: Delete
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var image = await context.GalleryImages
                .FirstOrDefaultAsync(g => g.Id == id);

            if (image == null)
            {
                return NotFound();
            }

            var imagePath = image.ImagePath;

            try
            {
                context.GalleryImages.Remove(image);

                await context.SaveChangesAsync();
            }
            catch (DbUpdateException ex)
            {
                logger.LogError(
                    ex, "Could not delete gallery image.");

                TempData["ErrorMessage"] =
                    "Снимката не може да бъде изтрита.";

                return RedirectToAction(nameof(Index));
            }

            await DeleteIfUnusedAsync(imagePath);

            TempData["SuccessMessage"] =
                "Снимката е изтрита успешно.";

            return RedirectToAction(nameof(Index));
        }

        // Load existing categories
        private async Task<List<string>> GetCategoriesAsync()
        {
            return await context.GalleryImages
                .AsNoTracking()
                .Select(g => g.Category)
                .Distinct()
                .OrderBy(c => c)
                .ToListAsync();
        }

        // Validate uploaded files
        private async Task ValidateFilesAsync(
            List<IFormFile> files,
            bool required,
            int maxFiles)
        {
            if (required && files.Count == 0)
            {
                ModelState.AddModelError(
                    "Files",
                    "Изберете поне една снимка.");

                return;
            }

            if (files.Count > maxFiles)
            {
                ModelState.AddModelError(
                    "Files",
                    $"Можете да изберете максимум {maxFiles} снимки.");

                return;
            }

            foreach (var file in files)
            {
                if (file.Length == 0 ||
                    file.Length > MaxFileSize)
                {
                    ModelState.AddModelError(
                        "Files",
                        $"Невалиден размер на файла: {file.FileName}. " +
                        "Максималният размер е 5 MB.");

                    continue;
                }

                var extension = Path
                    .GetExtension(file.FileName)
                    .ToLowerInvariant();

                if (extension != ".jpg" &&
                    extension != ".jpeg" &&
                    extension != ".png" &&
                    extension != ".webp")
                {
                    ModelState.AddModelError(
                        "Files",
                        $"Неподдържан формат: {file.FileName}.");

                    continue;
                }

                if (!await HasValidSignatureAsync(file, extension))
                {
                    ModelState.AddModelError(
                        "Files",
                        $"Невалидно съдържание на снимката: {file.FileName}.");
                }
            }
        }

        // Validate image signature
        private static async Task<bool> HasValidSignatureAsync(
            IFormFile file,
            string extension)
        {
            var header = new byte[12];

            using var stream = file.OpenReadStream();

            var bytesRead = await stream.ReadAtLeastAsync(
                header.AsMemory(),
                header.Length,
                false);

            if (extension == ".jpg" ||
                extension == ".jpeg")
            {
                return bytesRead >= 3 &&
                       header[0] == 0xFF &&
                       header[1] == 0xD8 &&
                       header[2] == 0xFF;
            }

            if (extension == ".png")
            {
                return bytesRead >= 8 &&
                       header[0] == 0x89 &&
                       header[1] == 0x50 &&
                       header[2] == 0x4E &&
                       header[3] == 0x47 &&
                       header[4] == 0x0D &&
                       header[5] == 0x0A &&
                       header[6] == 0x1A &&
                       header[7] == 0x0A;
            }

            if (extension == ".webp")
            {
                return bytesRead >= 12 &&
                       header[0] == 0x52 &&
                       header[1] == 0x49 &&
                       header[2] == 0x46 &&
                       header[3] == 0x46 &&
                       header[8] == 0x57 &&
                       header[9] == 0x45 &&
                       header[10] == 0x42 &&
                       header[11] == 0x50;
            }

            return false;
        }

        // Save uploaded image
        private async Task<string> SaveImageAsync(IFormFile file)
        {
            var folder = Path.Combine(
                environment.WebRootPath,
                "uploads",
                "gallery");

            Directory.CreateDirectory(folder);

            var extension = Path
                .GetExtension(file.FileName)
                .ToLowerInvariant();

            var fileName =
                Guid.NewGuid().ToString("N") + extension;

            var fullPath = Path.Combine(folder, fileName);

            try
            {
                using var stream = new FileStream(
                    fullPath,
                    FileMode.CreateNew);

                await file.CopyToAsync(stream);
            }
            catch
            {
                DeleteImageFile(UploadPath + fileName);
                throw;
            }

            return UploadPath + fileName;
        }

        // Delete only unused uploaded images
        private async Task DeleteIfUnusedAsync(string imagePath)
        {
            try
            {
                var isUsed = await context.GalleryImages
                    .AnyAsync(g => g.ImagePath == imagePath);

                if (!isUsed)
                {
                    DeleteImageFile(imagePath);
                }
            }
            catch (Exception ex)
            {
                logger.LogWarning(
                    ex, "Could not clean up gallery image.");
            }
        }

        private void DeleteImageFile(string imagePath)
        {
            if (!imagePath.StartsWith(
                UploadPath,
                StringComparison.Ordinal))
            {
                return;
            }

            var fileName = imagePath[UploadPath.Length..];

            if (fileName.Contains('/') ||
                fileName.Contains('\\') ||
                !Guid.TryParseExact(
                    Path.GetFileNameWithoutExtension(fileName),
                    "N",
                    out _))
            {
                return;
            }

            var extension = Path.GetExtension(fileName)
                .ToLowerInvariant();

            if (extension != ".jpg" &&
                extension != ".jpeg" &&
                extension != ".png" &&
                extension != ".webp")
            {
                return;
            }

            var fullPath = Path.Combine(
                environment.WebRootPath,
                "uploads",
                "gallery",
                fileName);

            try
            {
                if (System.IO.File.Exists(fullPath))
                {
                    System.IO.File.Delete(fullPath);
                }
            }
            catch (Exception ex)
            {
                logger.LogWarning(
                    ex, "Could not delete gallery file.");
            }
        }
    }
}