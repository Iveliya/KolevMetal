using KolevMetal.Data;
using KolevMetal.Areas.Admin.ViewModels.Review;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace KolevMetal.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class ReviewController : Controller
    {
        private readonly ApplicationDbContext context;

        public ReviewController(ApplicationDbContext context)
        {
            this.context = context;
        }

        // GET: Index
        [HttpGet]
        public async Task<IActionResult> Index(
            string? searchTerm,
            string status = "all",
            int? rating = null,
            string sort = "newest")
        {
            var query = context.Reviews
                .AsNoTracking()
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(searchTerm))
            {
                searchTerm = searchTerm.Trim();

                query = query.Where(r =>
                    r.CustomerName.Contains(searchTerm) ||
                    r.Comment.Contains(searchTerm) ||
                    (r.User.Email != null &&
                     r.User.Email.Contains(searchTerm)));
            }

            query = status switch
            {
                "approved" => query.Where(r => r.IsApproved),

                "pending" => query.Where(r => !r.IsApproved),

                _ => query
            };

            if (rating.HasValue &&
                rating.Value >= 1 &&
                rating.Value <= 5)
            {
                query = query.Where(r =>
                    r.Rating == rating.Value);
            }

            query = sort switch
            {
                "oldest" => query
                    .OrderBy(r => r.CreatedOn),

                "rating_desc" => query
                    .OrderByDescending(r => r.Rating)
                    .ThenByDescending(r => r.CreatedOn),

                "rating_asc" => query
                    .OrderBy(r => r.Rating)
                    .ThenByDescending(r => r.CreatedOn),

                "pending_first" => query
                    .OrderBy(r => r.IsApproved)
                    .ThenByDescending(r => r.CreatedOn),

                _ => query
                    .OrderByDescending(r => r.CreatedOn)
            };

            var reviews = await query
                .Select(r => new ReviewListItemViewModel
                {
                    Id = r.Id,

                    CustomerName = r.CustomerName,

                    Email = r.User.Email,

                    Rating = r.Rating,

                    Comment = r.Comment,

                    CreatedOn = r.CreatedOn,

                    IsApproved = r.IsApproved
                })
                .ToListAsync();

            var totalReviews = await context.Reviews
                .CountAsync();

            var approvedReviews = await context.Reviews
                .CountAsync(r => r.IsApproved);

            var averageRating = await context.Reviews
                .Where(r => r.IsApproved)
                .AverageAsync(r => (double?)r.Rating) ?? 0;

            var model = new ReviewIndexViewModel
            {
                Reviews = reviews,

                SearchTerm = searchTerm,

                Status = status,

                Rating = rating,

                Sort = sort,

                TotalReviews = totalReviews,

                ApprovedReviews = approvedReviews,

                PendingReviews = totalReviews - approvedReviews,

                AverageRating = averageRating
            };

            return View(model);
        }

        // POST: ChangeApproval
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangeApproval(
            int id,
            bool isApproved)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest();
            }

            var updatedRows = await context.Reviews
                .Where(r => r.Id == id)
                .ExecuteUpdateAsync(setters =>
                    setters.SetProperty(
                        r => r.IsApproved,
                        isApproved));

            if (updatedRows == 0)
            {
                return NotFound();
            }

            TempData["SuccessMessage"] = isApproved
                ? "Отзивът е одобрен успешно."
                : "Отзивът е скрит от публичния сайт.";

            return RedirectToAction(nameof(Index));
        }

        // POST: Delete
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var review = await context.Reviews
                .FirstOrDefaultAsync(r => r.Id == id);

            if (review == null)
            {
                return NotFound();
            }

            try
            {
                context.Reviews.Remove(review);

                await context.SaveChangesAsync();

                TempData["SuccessMessage"] =
                    "Отзивът е изтрит успешно.";
            }
            catch (DbUpdateException)
            {
                TempData["ErrorMessage"] =
                    "Отзивът не може да бъде изтрит.";
            }

            return RedirectToAction(nameof(Index));
        }
    }
}