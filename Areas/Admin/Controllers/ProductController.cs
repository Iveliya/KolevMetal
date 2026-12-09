using KolevMetal.Data;
using KolevMetal.Entities;
using KolevMetal.Areas.Admin.ViewModels.Product;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;

namespace KolevMetal.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class ProductController : Controller
    {
        private readonly ApplicationDbContext context;
        private readonly IWebHostEnvironment environment;

        private const int MaxImages = 10;
        private const long MaxImageSize = 5 * 1024 * 1024;

        private static readonly string[] AllowedExtensions =
        {
            ".jpg",
            ".jpeg",
            ".png",
            ".webp"
        };

        public ProductController(
            ApplicationDbContext context,
            IWebHostEnvironment environment)
        {
            this.context = context;
            this.environment = environment;
        }


        // =========================================
        // INDEX - PRODUCTS, SEARCH, FILTER, SORT
        // =========================================

        [HttpGet]
        public async Task<IActionResult> Index(
            string? searchTerm,
            int? categoryId,
            string status = "all",
            string sort = "newest")
        {
            var query = context.Products
                .AsNoTracking()
                .AsQueryable();

            // Search

            if (!string.IsNullOrWhiteSpace(searchTerm))
            {
                searchTerm = searchTerm.Trim();

                query = query.Where(p =>
                    p.Name.Contains(searchTerm) ||
                    p.Description.Contains(searchTerm));
            }

            // Category filter

            if (categoryId.HasValue)
            {
                query = query.Where(p =>
                    p.CategoryId == categoryId.Value);
            }

            // Status filter

            if (status == "active")
            {
                query = query.Where(p => p.IsActive);
            }
            else if (status == "inactive")
            {
                query = query.Where(p => !p.IsActive);
            }

            // Sorting

            query = sort switch
            {
                "name_asc" =>
                    query.OrderBy(p => p.Name),

                "name_desc" =>
                    query.OrderByDescending(p => p.Name),

                "price_asc" =>
                    query.OrderBy(p => p.Price),

                "price_desc" =>
                    query.OrderByDescending(p => p.Price),

                "stock_asc" =>
                    query.OrderBy(p => p.StockQuantity),

                _ =>
                    query.OrderByDescending(p => p.CreatedOn)
            };

            var products = await query
                .Select(p => new ProductListItemViewModel
                {
                    Id = p.Id,

                    Name = p.Name,

                    CategoryName = p.Category.Name,

                    CategoryIsActive = p.Category.IsActive,

                    Price = p.Price,

                    StockQuantity = p.StockQuantity,

                    IsActive = p.IsActive,

                    ImagesCount = p.Images.Count,

                    HasOrders = p.OrderItems.Any(),

                    ImageUrl = p.Images
                        .OrderByDescending(i => i.IsMain)
                        .ThenBy(i => i.SortOrder)
                        .Select(i => i.ImagePath)
                        .FirstOrDefault()
                })
                .ToListAsync();

            var model = new ProductIndexViewModel
            {
                Products = products,

                Categories = await GetCategoriesAsync(),

                SearchTerm = searchTerm,

                CategoryId = categoryId,

                Status = status,

                Sort = sort,

                TotalProducts = await context.Products
                    .CountAsync(),

                ActiveProducts = await context.Products
                    .CountAsync(p => p.IsActive),

                InactiveProducts = await context.Products
                    .CountAsync(p => !p.IsActive)
            };

            return View(model);
        }


        // =========================================
        // CREATE - GET
        // =========================================

        [HttpGet]
        public async Task<IActionResult> Create()
        {
            var model = new ProductFormViewModel
            {
                Categories = await GetCategoriesAsync()
            };

            return View(model);
        }


        // =========================================
        // CREATE - POST
        // =========================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        [RequestSizeLimit(60 * 1024 * 1024)]
        public async Task<IActionResult> Create(
            ProductFormViewModel model)
        {
            await ValidateProductAsync(model);

            await ValidateImagesAsync(model, 0);

            if (!ModelState.IsValid)
            {
                model.Categories = await GetCategoriesAsync();

                return View(model);
            }

            var product = new Product
            {
                Name = model.Name.Trim(),

                Description = model.Description.Trim(),

                Price = model.Price,

                StockQuantity = model.StockQuantity,

                CategoryId = model.CategoryId,

                IsActive = model.IsActive,

                CreatedOn = DateTime.UtcNow
            };

            var savedPaths = new List<string>();

            try
            {
                await SaveImagesAsync(
                    product,
                    model.NewImages,
                    savedPaths);

                context.Products.Add(product);

                await context.SaveChangesAsync();
            }
            catch
            {
                foreach (var path in savedPaths)
                {
                    DeletePhysicalImage(path);
                }

                throw;
            }

            TempData["SuccessMessage"] =
                "Продуктът е добавен успешно.";

            return RedirectToAction(nameof(Index));
        }


        // =========================================
        // EDIT - GET
        // =========================================

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var product = await context.Products
                .AsNoTracking()
                .Include(p => p.Images)
                .FirstOrDefaultAsync(p => p.Id == id);

            if (product == null)
            {
                return NotFound();
            }

            var model = new ProductFormViewModel
            {
                Id = product.Id,

                Name = product.Name,

                Description = product.Description,

                Price = product.Price,

                StockQuantity = product.StockQuantity,

                CategoryId = product.CategoryId,

                IsActive = product.IsActive,

                Categories = await GetCategoriesAsync(),

                ExistingImages = product.Images
                    .OrderByDescending(i => i.IsMain)
                    .ThenBy(i => i.SortOrder)
                    .Select(i => new ProductImageViewModel
                    {
                        Id = i.Id,

                        ImageUrl = i.ImagePath,

                        IsMain = i.IsMain,

                        SortOrder = i.SortOrder
                    })
                    .ToList()
            };

            return View(model);
        }


        // =========================================
        // EDIT - POST
        // =========================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        [RequestSizeLimit(60 * 1024 * 1024)]
        public async Task<IActionResult> Edit(
            int id,
            ProductFormViewModel model)
        {
            if (id != model.Id)
            {
                return BadRequest();
            }

            var product = await context.Products
                .Include(p => p.Images)
                .FirstOrDefaultAsync(p => p.Id == id);

            if (product == null)
            {
                return NotFound();
            }

            await ValidateProductAsync(model);

            await ValidateImagesAsync(
                model,
                product.Images.Count);

            if (!ModelState.IsValid)
            {
                model.Categories = await GetCategoriesAsync();

                model.ExistingImages = product.Images
                    .OrderByDescending(i => i.IsMain)
                    .ThenBy(i => i.SortOrder)
                    .Select(i => new ProductImageViewModel
                    {
                        Id = i.Id,

                        ImageUrl = i.ImagePath,

                        IsMain = i.IsMain,

                        SortOrder = i.SortOrder
                    })
                    .ToList();

                return View(model);
            }

            product.Name = model.Name.Trim();

            product.Description = model.Description.Trim();

            product.Price = model.Price;

            product.StockQuantity = model.StockQuantity;

            product.CategoryId = model.CategoryId;

            product.IsActive = model.IsActive;

            product.UpdatedOn = DateTime.UtcNow;

            var savedPaths = new List<string>();

            try
            {
                await SaveImagesAsync(
                    product,
                    model.NewImages,
                    savedPaths);

                await context.SaveChangesAsync();
            }
            catch
            {
                foreach (var path in savedPaths)
                {
                    DeletePhysicalImage(path);
                }

                throw;
            }

            TempData["SuccessMessage"] =
                "Продуктът е редактиран успешно.";

            return RedirectToAction(nameof(Index));
        }


        // =========================================
        // ACTIVATE / DEACTIVATE PRODUCT
        // =========================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleStatus(int id)
        {
            var product = await context.Products
                .FindAsync(id);

            if (product == null)
            {
                return NotFound();
            }

            product.IsActive = !product.IsActive;

            product.UpdatedOn = DateTime.UtcNow;

            await context.SaveChangesAsync();

            TempData["SuccessMessage"] = product.IsActive
                ? "Продуктът е активиран успешно."
                : "Продуктът е деактивиран успешно.";

            return RedirectToAction(nameof(Index));
        }


        // =========================================
        // SET MAIN IMAGE
        // =========================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SetMainImage(
            int productId,
            int imageId)
        {
            var product = await context.Products
                .Include(p => p.Images)
                .FirstOrDefaultAsync(p => p.Id == productId);

            if (product == null)
            {
                return NotFound();
            }

            var selectedImage = product.Images
                .FirstOrDefault(i => i.Id == imageId);

            if (selectedImage == null)
            {
                return NotFound();
            }

            foreach (var image in product.Images)
            {
                image.IsMain = image.Id == imageId;
            }

            product.UpdatedOn = DateTime.UtcNow;

            await context.SaveChangesAsync();

            TempData["SuccessMessage"] =
                "Основната снимка е променена успешно.";

            return RedirectToAction(
                nameof(Edit),
                new { id = productId });
        }


        // =========================================
        // DELETE PRODUCT IMAGE
        // =========================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteImage(
            int productId,
            int imageId)
        {
            var product = await context.Products
                .Include(p => p.Images)
                .FirstOrDefaultAsync(p => p.Id == productId);

            if (product == null)
            {
                return NotFound();
            }

            var image = product.Images
                .FirstOrDefault(i => i.Id == imageId);

            if (image == null)
            {
                return NotFound();
            }

            bool wasMain = image.IsMain;

            string imagePath = image.ImagePath;

            product.Images.Remove(image);

            context.ProductImages.Remove(image);

            if (wasMain)
            {
                var nextImage = product.Images
                    .OrderBy(i => i.SortOrder)
                    .FirstOrDefault();

                if (nextImage != null)
                {
                    nextImage.IsMain = true;
                }
            }

            product.UpdatedOn = DateTime.UtcNow;

            await context.SaveChangesAsync();

            DeletePhysicalImage(imagePath);

            TempData["SuccessMessage"] =
                "Снимката е изтрита успешно.";

            return RedirectToAction(
                nameof(Edit),
                new { id = productId });
        }


        // =========================================
        // DELETE PRODUCT
        // =========================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var product = await context.Products
                .Include(p => p.Images)
                .FirstOrDefaultAsync(p => p.Id == id);

            if (product == null)
            {
                return NotFound();
            }

            bool hasOrders = await context.OrderItems
                .AnyAsync(i => i.ProductId == id);

            if (hasOrders)
            {
                TempData["ErrorMessage"] =
                    "Продуктът участва в поръчки и не може " +
                    "да бъде изтрит. Можете да го деактивирате.";

                return RedirectToAction(nameof(Index));
            }

            var imagePaths = product.Images
                .Select(i => i.ImagePath)
                .ToList();

            context.Products.Remove(product);

            try
            {
                await context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                TempData["ErrorMessage"] =
                    "Продуктът не може да бъде изтрит.";

                return RedirectToAction(nameof(Index));
            }

            foreach (var imagePath in imagePaths)
            {
                DeletePhysicalImage(imagePath);
            }

            TempData["SuccessMessage"] =
                "Продуктът е изтрит успешно.";

            return RedirectToAction(nameof(Index));
        }


        // =========================================
        // GET CATEGORIES
        // =========================================

        private async Task<List<SelectListItem>>
            GetCategoriesAsync()
        {
            return await context.Categories
                .AsNoTracking()
                .OrderBy(c => c.Name)
                .Select(c => new SelectListItem
                {
                    Value = c.Id.ToString(),

                    Text = c.IsActive
                        ? c.Name
                        : c.Name + " (неактивна)"
                })
                .ToListAsync();
        }


        // =========================================
        // VALIDATE PRODUCT
        // =========================================

        private async Task ValidateProductAsync(
            ProductFormViewModel model)
        {
            bool categoryExists = await context.Categories
                .AnyAsync(c => c.Id == model.CategoryId);

            if (!categoryExists)
            {
                ModelState.AddModelError(
                    nameof(model.CategoryId),
                    "Избраната категория не съществува.");
            }

            if (string.IsNullOrWhiteSpace(model.Name))
            {
                ModelState.AddModelError(
                    nameof(model.Name),
                    "Въведете име на продукта.");
            }

            if (string.IsNullOrWhiteSpace(model.Description))
            {
                ModelState.AddModelError(
                    nameof(model.Description),
                    "Въведете описание на продукта.");
            }

            if (decimal.Round(model.Price, 2) != model.Price)
            {
                ModelState.AddModelError(
                    nameof(model.Price),
                    "Цената може да съдържа максимум " +
                    "два знака след десетичния разделител.");
            }
        }


        // =========================================
        // VALIDATE IMAGES
        // =========================================

        private async Task ValidateImagesAsync(
            ProductFormViewModel model,
            int existingImagesCount)
        {
            if (existingImagesCount + model.NewImages.Count
                > MaxImages)
            {
                ModelState.AddModelError(
                    nameof(model.NewImages),
                    $"Можете да добавите максимум " +
                    $"{MaxImages} снимки.");

                return;
            }

            foreach (var file in model.NewImages)
            {
                var extension = Path
                    .GetExtension(file.FileName)
                    .ToLowerInvariant();

                if (!AllowedExtensions.Contains(extension))
                {
                    ModelState.AddModelError(
                        nameof(model.NewImages),
                        "Позволени формати: " +
                        "JPG, JPEG, PNG и WEBP.");

                    continue;
                }

                if (file.Length == 0 ||
                    file.Length > MaxImageSize)
                {
                    ModelState.AddModelError(
                        nameof(model.NewImages),
                        "Всяка снимка трябва да бъде " +
                        "непразен файл до 5 MB.");

                    continue;
                }

                if (!await HasValidImageSignatureAsync(
                     file,
                     extension))
                {
                    ModelState.AddModelError(
                        nameof(model.NewImages),
                        $"Файлът „{file.FileName}“ не отговаря " +
                        $"на формата {extension}.");
                }
            }
        }


        // =========================================
        // VALIDATE IMAGE SIGNATURE
        // =========================================

        private static async Task<bool>
            HasValidImageSignatureAsync(
                IFormFile file,
                string extension)
        {
            await using var stream = file.OpenReadStream();

            var header = new byte[12];

            int bytesRead = await stream.ReadAtLeastAsync(
    header.AsMemory(),
    header.Length,
    false);

            return extension switch
            {
                ".jpg" or ".jpeg" =>
                    bytesRead >= 3 &&
                    header[0] == 0xFF &&
                    header[1] == 0xD8 &&
                    header[2] == 0xFF,

                ".png" =>
                    bytesRead >= 8 &&
                    header.Take(8).SequenceEqual(
                        new byte[]
                        {
                            137, 80, 78, 71,
                            13, 10, 26, 10
                        }),

                ".webp" =>
                    bytesRead >= 12 &&
                    header[0] == 'R' &&
                    header[1] == 'I' &&
                    header[2] == 'F' &&
                    header[3] == 'F' &&
                    header[8] == 'W' &&
                    header[9] == 'E' &&
                    header[10] == 'B' &&
                    header[11] == 'P',

                _ => false
            };
        }


        // =========================================
        // SAVE PRODUCT IMAGES
        // =========================================

        private async Task SaveImagesAsync(
            Product product,
            List<IFormFile> files,
            List<string> savedPaths)
        {
            if (files.Count == 0)
            {
                return;
            }

            var uploadFolder = Path.Combine(
                environment.WebRootPath,
                "uploads",
                "products");

            Directory.CreateDirectory(uploadFolder);

            int sortOrder = product.Images.Any()
                ? product.Images.Max(i => i.SortOrder) + 1
                : 1;

            bool hasMainImage =
                product.Images.Any(i => i.IsMain);

            foreach (var file in files)
            {
                var extension = Path
                    .GetExtension(file.FileName)
                    .ToLowerInvariant();

                var fileName =
                    Guid.NewGuid().ToString("N") + extension;

                var filePath = Path.Combine(
                    uploadFolder,
                    fileName);

                var imagePath =
                    "/uploads/products/" + fileName;

                await using (var stream = new FileStream(
                    filePath,
                    FileMode.CreateNew))
                {
                    savedPaths.Add(imagePath);

                    await file.CopyToAsync(stream);
                }

                var image = new ProductImage
                {
                    ImagePath = imagePath,

                    IsMain = !hasMainImage,

                    SortOrder = sortOrder++
                };

                product.Images.Add(image);

                hasMainImage = true;
            }
        }


        // =========================================
        // DELETE PHYSICAL IMAGE
        // =========================================

        private void DeletePhysicalImage(string imagePath)
        {
            const string prefix = "/uploads/products/";

            if (string.IsNullOrWhiteSpace(imagePath) ||
                !imagePath.StartsWith(
                    prefix,
                    StringComparison.Ordinal))
            {
                return;
            }

            var fileName = imagePath[prefix.Length..];

            if (string.IsNullOrWhiteSpace(fileName) ||
                fileName == "." ||
                fileName == ".." ||
                fileName != Path.GetFileName(fileName) ||
                fileName.Contains('\\') ||
                fileName.Contains('/'))
            {
                return;
            }

            var physicalPath = Path.Combine(
                environment.WebRootPath,
                "uploads",
                "products",
                fileName);

            try
            {
                if (System.IO.File.Exists(physicalPath))
                {
                    System.IO.File.Delete(physicalPath);
                }
            }
            catch (IOException)
            {
                // File cleanup failed.
            }
            catch (UnauthorizedAccessException)
            {
                // File cleanup failed.
            }
        }
    }
}