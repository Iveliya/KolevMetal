using KolevMetal.Data;
using KolevMetal.Entities;
using KolevMetal.ViewModels.Contact;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace KolevMetal.Controllers
{
    public class ContactController : Controller
    {
        private readonly ApplicationDbContext context;
        private readonly UserManager<ApplicationUser> userManager;

        public ContactController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager)
        {
            this.context = context;
            this.userManager = userManager;
        }


        // GET: Contact
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var model = new ContactIndexViewModel
            {
                Company = await GetCompanyInfoAsync()
            };

            // Automatically fill user information
            if (User.Identity?.IsAuthenticated == true)
            {
                var user = await userManager.GetUserAsync(User);

                if (user != null)
                {
                    model.Form.Name =
                        $"{user.FirstName} {user.LastName}";

                    model.Form.Email =
                        user.Email ?? string.Empty;

                    model.Form.Phone = user.PhoneNumber;
                }
            }

            return View(model);
        }


        // POST: Contact
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Index(
            ContactIndexViewModel model)
        {
            if (ModelState.IsValid &&
                model.Form.Message.Trim().Length < 10)
            {
                ModelState.AddModelError(
                    "Form.Message",
                    "Съобщението трябва да съдържа поне 10 символа.");
            }

            if (!ModelState.IsValid)
            {
                model.Company = await GetCompanyInfoAsync();

                return View(model);
            }

            var contactMessage = new ContactMessage
            {
                Name = model.Form.Name.Trim(),

                Email = model.Form.Email.Trim(),

                Phone = model.Form.Phone?.Trim(),

                Subject = model.Form.Subject.Trim(),

                Message = model.Form.Message.Trim(),

                CreatedOn = DateTime.UtcNow,

                IsRead = false
            };

            context.ContactMessages.Add(contactMessage);

            await context.SaveChangesAsync();

            TempData["ContactSuccess"] =
                "Вашето съобщение е изпратено успешно. " +
                "Ще се свържем с Вас възможно най-скоро.";

            return RedirectToAction(nameof(Index));
        }


        // Get company information
        private async Task<CompanyContactViewModel>
            GetCompanyInfoAsync()
        {
            var company = await context.Set<CompanyInfo>()
                .AsNoTracking()
                .OrderBy(c => c.Id)
                .Select(c => new CompanyContactViewModel
                {
                    CompanyName = c.CompanyName,

                    Phone = c.Phone,

                    Email = c.Email,

                    Address = c.Address,

                    WorkingHours = c.WorkingHours
                })
                .FirstOrDefaultAsync();

            return company ?? new CompanyContactViewModel
            {
                CompanyName = "Колев Метал"
            };
        }
    }
}