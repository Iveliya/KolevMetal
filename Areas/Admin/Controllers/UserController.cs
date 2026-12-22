using KolevMetal.Data;
using KolevMetal.Entities;
using KolevMetal.Areas.Admin.ViewModels.User;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace KolevMetal.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class UserController : Controller
    {
        private readonly ApplicationDbContext context;
        private readonly UserManager<ApplicationUser> userManager;

        public UserController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager)
        {
            this.context = context;
            this.userManager = userManager;
        }

        // GET: Index
        [HttpGet]
        public async Task<IActionResult> Index(
            string? searchTerm,
            string role = "all",
            string status = "all",
            string sort = "newest")
        {
            var now = DateTimeOffset.UtcNow;

            var query = context.Users
                .AsNoTracking()
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(searchTerm))
            {
                searchTerm = searchTerm.Trim();

                query = query.Where(u =>
                    u.FirstName.Contains(searchTerm) ||
                    u.LastName.Contains(searchTerm) ||
                    (u.FirstName + " " + u.LastName)
                        .Contains(searchTerm) ||
                    (u.Email != null &&
                     u.Email.Contains(searchTerm)) ||
                    (u.PhoneNumber != null &&
                     u.PhoneNumber.Contains(searchTerm)) ||
                    (u.CompanyName != null &&
                     u.CompanyName.Contains(searchTerm)));
            }

            var adminIds =
                from userRole in context.UserRoles
                join identityRole in context.Roles
                    on userRole.RoleId equals identityRole.Id
                where identityRole.NormalizedName == "ADMIN"
                select userRole.UserId;

            var customerIds =
                from userRole in context.UserRoles
                join identityRole in context.Roles
                    on userRole.RoleId equals identityRole.Id
                where identityRole.NormalizedName == "CUSTOMER"
                select userRole.UserId;

            query = role switch
            {
                "Admin" => query.Where(u =>
                    adminIds.Contains(u.Id)),

                "Customer" => query.Where(u =>
                    customerIds.Contains(u.Id)),

                _ => query
            };

            query = status switch
            {
                "locked" => query.Where(u =>
                    u.LockoutEnabled &&
                    u.LockoutEnd > now),

                "active" => query.Where(u =>
                    !u.LockoutEnabled ||
                    u.LockoutEnd == null ||
                    u.LockoutEnd <= now),

                _ => query
            };

            query = sort switch
            {
                "oldest" => query
                    .OrderBy(u => u.CreatedOn),

                "name_asc" => query
                    .OrderBy(u => u.FirstName)
                    .ThenBy(u => u.LastName),

                "orders_desc" => query
                    .OrderByDescending(u => u.Orders.Count),

                _ => query
                    .OrderByDescending(u => u.CreatedOn)
            };

            var users = await query
                .Select(u => new UserListItemViewModel
                {
                    Id = u.Id,
                    FirstName = u.FirstName,
                    LastName = u.LastName,
                    Email = u.Email,
                    PhoneNumber = u.PhoneNumber,
                    CompanyName = u.CompanyName,
                    CreatedOn = u.CreatedOn,

                    IsLocked = u.LockoutEnabled &&
                               u.LockoutEnd > now,

                    OrdersCount = u.Orders.Count,

                    InquiriesCount = u.Inquiries.Count
                })
                .ToListAsync();

            var userRoles = await (
                from userRole in context.UserRoles
                join identityRole in context.Roles
                    on userRole.RoleId equals identityRole.Id
                select new
                {
                    userRole.UserId,
                    RoleName = identityRole.Name
                })
                .ToListAsync();

            var rolesLookup = userRoles
                .ToLookup(r => r.UserId, r => r.RoleName!);

            foreach (var user in users)
            {
                user.Roles = rolesLookup[user.Id].ToList();
            }

            var model = new UserIndexViewModel
            {
                Users = users,

                SearchTerm = searchTerm,

                Role = role,

                Status = status,

                Sort = sort,

                TotalUsers = await context.Users.CountAsync(),

                TotalAdmins = await adminIds
                    .Distinct()
                    .CountAsync(),

                TotalCustomers = await customerIds
                    .Distinct()
                    .CountAsync(),

                LockedUsers = await context.Users
                    .CountAsync(u =>
                        u.LockoutEnabled &&
                        u.LockoutEnd > now)
            };

            return View(model);
        }

        // GET: Details
        [HttpGet]
        public async Task<IActionResult> Details(string id)
        {
            var now = DateTimeOffset.UtcNow;

            var model = await context.Users
                .AsNoTracking()
                .Where(u => u.Id == id)
                .Select(u => new UserDetailsViewModel
                {
                    Id = u.Id,
                    FirstName = u.FirstName,
                    LastName = u.LastName,
                    Email = u.Email,
                    PhoneNumber = u.PhoneNumber,
                    CompanyName = u.CompanyName,
                    CreatedOn = u.CreatedOn,
                    EmailConfirmed = u.EmailConfirmed,

                    IsLocked = u.LockoutEnabled &&
                               u.LockoutEnd > now,

                    OrdersCount = u.Orders.Count,

                    InquiriesCount = u.Inquiries.Count,

                    ReviewsCount = u.Reviews.Count
                })
                .FirstOrDefaultAsync();

            if (model == null)
            {
                return NotFound();
            }

            var user = await userManager.FindByIdAsync(id);

            if (user == null)
            {
                return NotFound();
            }

            model.Roles = (await userManager
                .GetRolesAsync(user))
                .ToList();

            model.IsCurrentUser =
                userManager.GetUserId(User) == id;

            return View(model);
        }

        // POST: ChangeLockStatus
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangeLockStatus(
            string id,
            bool locked)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest();
            }

            var user = await userManager.FindByIdAsync(id);

            if (user == null)
            {
                return NotFound();
            }

            if (userManager.GetUserId(User) == id ||
                await userManager.IsInRoleAsync(user, "Admin"))
            {
                TempData["ErrorMessage"] =
                    "Администраторски профил не може да бъде блокиран.";

                return RedirectToAction(nameof(Details), new { id });
            }

            user.LockoutEnabled = true;

            user.LockoutEnd = locked
                ? DateTimeOffset.UtcNow.AddYears(100)
                : null;

            user.AccessFailedCount = 0;

            var result = await userManager
                .UpdateSecurityStampAsync(user);

            if (!result.Succeeded)
            {
                TempData["ErrorMessage"] =
                    "Възникна грешка при промяна на статуса.";
            }
            else
            {
                TempData["SuccessMessage"] = locked
                    ? "Потребителят е блокиран успешно."
                    : "Потребителят е отблокиран успешно.";
            }

            return RedirectToAction(nameof(Details), new { id });
        }

        // POST: PromoteToAdmin
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> PromoteToAdmin(string id)
        {
            var user = await userManager.FindByIdAsync(id);

            if (user == null)
            {
                return NotFound();
            }

            if (userManager.GetUserId(User) == id ||
                await userManager.IsInRoleAsync(user, "Admin"))
            {
                TempData["ErrorMessage"] =
                    "Потребителят вече е администратор.";

                return RedirectToAction(nameof(Details), new { id });
            }

            if (await userManager.IsLockedOutAsync(user))
            {
                TempData["ErrorMessage"] =
                    "Блокиран потребител не може да стане администратор.";

                return RedirectToAction(nameof(Details), new { id });
            }

            await using var transaction =
                await context.Database.BeginTransactionAsync(
                    System.Data.IsolationLevel.Serializable);

            try
            {
                var result = await userManager
                    .AddToRoleAsync(user, "Admin");

                if (!result.Succeeded)
                {
                    await transaction.RollbackAsync();

                    TempData["ErrorMessage"] =
                        "Ролята не може да бъде променена.";

                    return RedirectToAction(
                        nameof(Details), new { id });
                }

                if (await userManager
                    .IsInRoleAsync(user, "Customer"))
                {
                    var removeResult = await userManager
                        .RemoveFromRoleAsync(user, "Customer");

                    if (!removeResult.Succeeded)
                    {
                        await transaction.RollbackAsync();

                        TempData["ErrorMessage"] =
                            "Ролята не може да бъде променена.";

                        return RedirectToAction(
                            nameof(Details), new { id });
                    }
                }

                var stampResult = await userManager
                    .UpdateSecurityStampAsync(user);

                if (!stampResult.Succeeded)
                {
                    await transaction.RollbackAsync();

                    TempData["ErrorMessage"] =
                        "Ролята не може да бъде променена.";

                    return RedirectToAction(
                        nameof(Details), new { id });
                }

                await transaction.CommitAsync();

                TempData["SuccessMessage"] =
                    "Потребителят вече е администратор.";
            }
            catch (DbUpdateException)
            {
                await transaction.RollbackAsync();

                TempData["ErrorMessage"] =
                    "Възникна грешка при промяна на ролята.";
            }

            return RedirectToAction(nameof(Details), new { id });
        }
    }
}