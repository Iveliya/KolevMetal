using KolevMetal.Data;
using KolevMetal.Entities;
using KolevMetal.ViewModels.Review;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace KolevMetal.Controllers
{
    public class ReviewController : Controller
    {
        private readonly ApplicationDbContext context;
        private readonly UserManager<ApplicationUser> userManager;

        public ReviewController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager)
        {
            this.context = context;
            this.userManager = userManager;
        }

        // GET: Index
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var model = await GetReviewsAsync();

            return View(model);
        }

        // POST: Create
        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            [Bind(Prefix = "Form")] ReviewFormViewModel form)
        {
            if (ModelState.IsValid &&
                form.Comment.Trim().Length < 10)
            {
                ModelState.AddModelError(
                    "Form.Comment",
                    "Коментарът трябва да съдържа поне 10 символа.");
            }

            if (!ModelState.IsValid)
            {
                var model = await GetReviewsAsync();

                model.Form = form;

                return View("Index", model);
            }

            var user = await userManager.GetUserAsync(User);

            if (user == null)
            {
                return Challenge();
            }

            if (await userManager.IsLockedOutAsync(user))
            {
                return Forbid();
            }

            var customerName =
                $"{user.FirstName} {user.LastName}".Trim();

            if (customerName.Length > 100)
            {
                customerName = customerName[..100];
            }

            var review = new Review
            {
                UserId = user.Id,

                CustomerName = customerName,

                Rating = form.Rating,

                Comment = form.Comment.Trim(),

                CreatedOn = DateTime.UtcNow,

                IsApproved = false
            };

            context.Reviews.Add(review);

            await context.SaveChangesAsync();

            TempData["ReviewSuccess"] =
                "Благодарим Ви за отзива! " +
                "Той ще бъде публикуван след одобрение.";

            return RedirectToAction(nameof(Index));
        }

        private async Task<ReviewIndexViewModel> GetReviewsAsync()
        {
            var reviews = await context.Reviews
                .AsNoTracking()
                .Where(r => r.IsApproved)
                .OrderByDescending(r => r.CreatedOn)
                .Select(r => new ReviewItemViewModel
                {
                    CustomerName = r.CustomerName,

                    Rating = r.Rating,

                    Comment = r.Comment,

                    CreatedOn = r.CreatedOn
                })
                .ToListAsync();

            return new ReviewIndexViewModel
            {
                Reviews = reviews,

                TotalReviews = reviews.Count,

                AverageRating = reviews.Any()
                    ? reviews.Average(r => r.Rating)
                    : 0
            };
        }
    }
}