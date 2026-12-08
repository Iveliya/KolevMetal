using KolevMetal.Data;
using KolevMetal.Entities;
using KolevMetal.Areas.Admin.ViewModels.Category;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace KolevMetal.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class CategoryController : Controller
    {
        private readonly ApplicationDbContext context;

        public CategoryController(ApplicationDbContext context)
        {
            this.context = context;
        }

        // GET: Categories
        [HttpGet]
        public async Task<IActionResult> Index(
            string? searchTerm,
            string status = "all")
        {
            var query = context.Categories
                .AsNoTracking()
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(searchTerm))
            {
                searchTerm = searchTerm.Trim();

                query = query.Where(c =>
                    c.Name.Contains(searchTerm));
            }

            if (status == "active")
            {
                query = query.Where(c => c.IsActive);
            }
            else if (status == "inactive")
            {
                query = query.Where(c => !c.IsActive);
            }

            var categories = await query
                .OrderBy(c => c.Name)
                .Select(c => new CategoryListItemViewModel
                {
                    Id = c.Id,
                    Name = c.Name,
                    Description = c.Description,
                    IsActive = c.IsActive,
                    ProductsCount = c.Products.Count
                })
                .ToListAsync();

            var model = new CategoryIndexViewModel
            {
                Categories = categories,
                SearchTerm = searchTerm,
                Status = status,

                TotalCategories =
                    await context.Categories.CountAsync(),

                ActiveCategories =
                    await context.Categories
                        .CountAsync(c => c.IsActive),

                InactiveCategories =
                    await context.Categories
                        .CountAsync(c => !c.IsActive)
            };

            return View(model);
        }

        // GET: Create
        [HttpGet]
        public IActionResult Create()
        {
            return View(new CategoryFormViewModel());
        }

        // POST: Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            CategoryFormViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var name = model.Name.Trim();

            bool exists = await context.Categories
                .AnyAsync(c => c.Name == name);

            if (exists)
            {
                ModelState.AddModelError(
                    nameof(model.Name),
                    "Вече съществува категория с това име.");

                return View(model);
            }

            var category = new Category
            {
                Name = name,
                Description = model.Description?.Trim(),
                IsActive = model.IsActive
            };

            context.Categories.Add(category);

            await context.SaveChangesAsync();

            TempData["SuccessMessage"] =
                "Категорията е добавена успешно.";

            return RedirectToAction(nameof(Index));
        }

        // GET: Edit
        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var category = await context.Categories
                .AsNoTracking()
                .FirstOrDefaultAsync(c => c.Id == id);

            if (category == null)
            {
                return NotFound();
            }

            var model = new CategoryFormViewModel
            {
                Id = category.Id,
                Name = category.Name,
                Description = category.Description,
                IsActive = category.IsActive
            };

            return View(model);
        }

        // POST: Edit
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            int id,
            CategoryFormViewModel model)
        {
            if (id != model.Id)
            {
                return BadRequest();
            }

            var category = await context.Categories
                .FindAsync(id);

            if (category == null)
            {
                return NotFound();
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var name = model.Name.Trim();

            bool exists = await context.Categories
                .AnyAsync(c =>
                    c.Name == name && c.Id != id);

            if (exists)
            {
                ModelState.AddModelError(
                    nameof(model.Name),
                    "Вече съществува категория с това име.");

                return View(model);
            }

            category.Name = name;
            category.Description = model.Description?.Trim();
            category.IsActive = model.IsActive;

            await context.SaveChangesAsync();

            TempData["SuccessMessage"] =
                "Категорията е редактирана успешно.";

            return RedirectToAction(nameof(Index));
        }

        // POST: ToggleStatus
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleStatus(int id)
        {
            var category = await context.Categories
                .FindAsync(id);

            if (category == null)
            {
                return NotFound();
            }

            category.IsActive = !category.IsActive;

            await context.SaveChangesAsync();

            TempData["SuccessMessage"] = category.IsActive
                ? "Категорията е активирана успешно."
                : "Категорията е деактивирана успешно.";

            return RedirectToAction(nameof(Index));
        }

        // POST: Delete
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var category = await context.Categories
                .FindAsync(id);

            if (category == null)
            {
                return NotFound();
            }

            bool hasProducts = await context.Products
                .AnyAsync(p => p.CategoryId == id);

            if (hasProducts)
            {
                TempData["ErrorMessage"] =
                    "Категорията не може да бъде изтрита, " +
                    "защото съдържа продукти.";

                return RedirectToAction(nameof(Index));
            }

            context.Categories.Remove(category);

            try
            {
                await context.SaveChangesAsync();

                TempData["SuccessMessage"] =
                    "Категорията е изтрита успешно.";
            }
            catch (DbUpdateException)
            {
                TempData["ErrorMessage"] =
                    "Категорията не може да бъде изтрита.";
            }

            return RedirectToAction(nameof(Index));
        }
    }
}