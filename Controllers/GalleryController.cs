using KolevMetal.Data;
using KolevMetal.ViewModels.Gallery;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace KolevMetal.Controllers
{
    public class GalleryController : Controller
    {
        private readonly ApplicationDbContext context;

        public GalleryController(ApplicationDbContext context)
        {
            this.context = context;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var images = await context.GalleryImages
                .AsNoTracking()
                .Where(g => g.IsActive)
                .OrderBy(g => g.SortOrder)
                .ThenByDescending(g => g.CreatedOn)
                .Select(g => new GalleryImageViewModel
                {
                    Id = g.Id,
                    Title = g.Title,
                    Description = g.Description,
                    Category = g.Category,
                    ImageUrl = g.ImagePath
                })
                .ToListAsync();

            var categories = images
                .Select(g => g.Category)
                .Distinct()
                .OrderBy(c => c)
                .ToList();

            var model = new GalleryIndexViewModel
            {
                Images = images,
                Categories = categories
            };

            return View(model);
        }
    }
}