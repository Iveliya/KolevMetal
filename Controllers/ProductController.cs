using KolevMetal.Data;
using KolevMetal.ViewModels.Product;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace KolevMetal.Controllers
{
    public class ProductController : Controller
    {
        private readonly ApplicationDbContext context;

        public ProductController(ApplicationDbContext context)
        {
            this.context = context;
        }

        public async Task<IActionResult> Index()
        {
            var products = await context.Products
                .AsNoTracking()
                .Where(p => p.IsActive && p.Category.IsActive)
                .Select(p => new ProductIndexViewModel
                {
                    Id = p.Id,

                    Name = p.Name,

                    Description = p.Description,

                    Price = p.Price,

                    CategoryName = p.Category.Name,

                    ImageUrls = p.Images
                        .OrderByDescending(i => i.IsMain)
                        .ThenBy(i => i.SortOrder)
                        .ThenBy(i => i.Id)
                        .Select(i => i.ImagePath)
                        .ToList()
                })
                .ToListAsync();

            return View(products);
        }
    }
}