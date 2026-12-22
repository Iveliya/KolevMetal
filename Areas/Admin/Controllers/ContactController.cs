using KolevMetal.Data;
using KolevMetal.Areas.Admin.ViewModels.Contact;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace KolevMetal.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class ContactController : Controller
    {
        private readonly ApplicationDbContext context;

        public ContactController(ApplicationDbContext context)
        {
            this.context = context;
        }

        // GET: Index
        [HttpGet]
        public async Task<IActionResult> Index(
            string? searchTerm,
            string status = "all",
            string sort = "newest")
        {
            var query = context.ContactMessages
                .AsNoTracking()
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(searchTerm))
            {
                searchTerm = searchTerm.Trim();

                query = query.Where(m =>
                    m.Name.Contains(searchTerm) ||
                    m.Email.Contains(searchTerm) ||
                    m.Subject.Contains(searchTerm) ||
                    m.Message.Contains(searchTerm) ||
                    (m.Phone != null &&
                     m.Phone.Contains(searchTerm)));
            }

            query = status switch
            {
                "read" => query.Where(m => m.IsRead),

                "unread" => query.Where(m => !m.IsRead),

                _ => query
            };

            query = sort switch
            {
                "oldest" => query
                    .OrderBy(m => m.CreatedOn),

                "name_asc" => query
                    .OrderBy(m => m.Name),

                "unread_first" => query
                    .OrderBy(m => m.IsRead)
                    .ThenByDescending(m => m.CreatedOn),

                _ => query
                    .OrderByDescending(m => m.CreatedOn)
            };

            var messages = await query
                .Select(m => new ContactListItemViewModel
                {
                    Id = m.Id,
                    Name = m.Name,
                    Email = m.Email,
                    Phone = m.Phone,
                    Subject = m.Subject,
                    CreatedOn = m.CreatedOn,
                    IsRead = m.IsRead
                })
                .ToListAsync();

            var totalMessages = await context.ContactMessages
                .CountAsync();

            var unreadMessages = await context.ContactMessages
                .CountAsync(m => !m.IsRead);

            var model = new ContactIndexViewModel
            {
                Messages = messages,

                SearchTerm = searchTerm,

                Status = status,

                Sort = sort,

                TotalMessages = totalMessages,

                UnreadMessages = unreadMessages,

                ReadMessages = totalMessages - unreadMessages
            };

            return View(model);
        }

        // GET: Details
        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var model = await context.ContactMessages
                .AsNoTracking()
                .Where(m => m.Id == id)
                .Select(m => new ContactDetailsViewModel
                {
                    Id = m.Id,
                    Name = m.Name,
                    Email = m.Email,
                    Phone = m.Phone,
                    Subject = m.Subject,
                    Message = m.Message,
                    CreatedOn = m.CreatedOn,
                    IsRead = m.IsRead
                })
                .FirstOrDefaultAsync();

            if (model == null)
            {
                return NotFound();
            }

            return View(model);
        }

        // POST: ChangeReadStatus
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangeReadStatus(
            int id,
            bool isRead,
            bool returnToDetails = false)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest();
            }

            var updatedRows = await context.ContactMessages
                .Where(m => m.Id == id)
                .ExecuteUpdateAsync(setters =>
                    setters.SetProperty(
                        m => m.IsRead,
                        isRead));

            if (updatedRows == 0)
            {
                return NotFound();
            }

            TempData["SuccessMessage"] = isRead
                ? "Съобщението е отбелязано като прочетено."
                : "Съобщението е отбелязано като непрочетено.";

            if (returnToDetails)
            {
                return RedirectToAction(
                    nameof(Details),
                    new { id });
            }

            return RedirectToAction(nameof(Index));
        }

        // POST: Delete
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var message = await context.ContactMessages
                .FirstOrDefaultAsync(m => m.Id == id);

            if (message == null)
            {
                return NotFound();
            }

            try
            {
                context.ContactMessages.Remove(message);

                await context.SaveChangesAsync();

                TempData["SuccessMessage"] =
                    "Съобщението е изтрито успешно.";
            }
            catch (DbUpdateException)
            {
                TempData["ErrorMessage"] =
                    "Съобщението не може да бъде изтрито.";
            }

            return RedirectToAction(nameof(Index));
        }
    }
}