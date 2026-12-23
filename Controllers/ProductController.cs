//using KolevMetal.Data;
//using KolevMetal.ViewModels.Product;
//using Microsoft.AspNetCore.Mvc;
//using Microsoft.EntityFrameworkCore;

//namespace KolevMetal.Controllers
//{
//    public class ProductController : Controller
//    {
//        private readonly ApplicationDbContext context;

//        public ProductController(ApplicationDbContext context)
//        {
//            this.context = context;
//        }

//        public async Task<IActionResult> Index()
//        {
//            var products = await context.Products
//                .AsNoTracking()
//                .Where(p => p.IsActive && p.Category.IsActive)
//                .Select(p => new ProductIndexViewModel
//                {
//                    Id = p.Id,

//                    Name = p.Name,

//                    Description = p.Description,

//                    Price = p.Price,

//                    CategoryName = p.Category.Name,

//                    ImageUrls = p.Images
//                        .OrderByDescending(i => i.IsMain)
//                        .ThenBy(i => i.SortOrder)
//                        .ThenBy(i => i.Id)
//                        .Select(i => i.ImagePath)
//                        .ToList()
//                })
//                .ToListAsync();

//            return View(products);
//        }
//    }
//}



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

        public async Task<IActionResult> Index(
            string? search,
            string? category,
            string? sort)
        {
            var query = context.Products
                .AsNoTracking()
                .Where(p => p.IsActive && p.Category.IsActive);

            ViewBag.Categories = await query
                .Select(p => p.Category.Name)
                .Distinct()
                .OrderBy(c => c)
                .ToListAsync();

            search = search?.Trim();

            if (!string.IsNullOrWhiteSpace(search))
            {
                query = query.Where(p =>
                    p.Name.Contains(search) ||
                    (p.Description != null &&
                     p.Description.Contains(search)));
            }

            if (!string.IsNullOrWhiteSpace(category))
            {
                query = query.Where(p =>
                    p.Category.Name == category);
            }

            query = sort switch
            {
                "price-asc" => query
                    .OrderBy(p => p.Price)
                    .ThenBy(p => p.Id),

                "price-desc" => query
                    .OrderByDescending(p => p.Price)
                    .ThenBy(p => p.Id),

                "name" => query
                    .OrderBy(p => p.Name)
                    .ThenBy(p => p.Id),

                _ => query.OrderByDescending(p => p.Id)
            };

            var products = await query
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

            ViewBag.Search = search;
            ViewBag.Category = category;
            ViewBag.Sort = sort;

            return View(products);
        }
    }
}
