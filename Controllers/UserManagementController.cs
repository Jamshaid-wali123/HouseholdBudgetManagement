
using HouseholdBudgetManagement.Data;
using HouseholdBudgetManagement.Models;
using HouseholdBudgetManagement.Models.Entities;
using HouseholdBudgetManagement.Models.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HouseholdBudgetManagement.Controllers
{
    [Authorize(Roles = "Admin")]
    public class UserManagementController : Controller
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly ApplicationDbContext _context;

        public UserManagementController(
            UserManager<ApplicationUser> userManager,
            ApplicationDbContext context)
        {
            _userManager = userManager;
            _context = context;
        }

        // USER MANAGEMENT - INDEX
        [HttpGet]
        public async Task<IActionResult> Index(string? searchTerm)
        {
            var usersQuery = _userManager.Users.AsQueryable();

            if (!string.IsNullOrWhiteSpace(searchTerm))
            {
                searchTerm = searchTerm.Trim();

                usersQuery = usersQuery.Where(u =>
                    u.FullName.Contains(searchTerm) ||
                    (u.Email != null && u.Email.Contains(searchTerm)));
            }

            var users = await usersQuery
                .OrderBy(u => u.FullName)
                .ToListAsync();

            var model = new UserManagementViewModel
            {
                SearchTerm = searchTerm
            };

            foreach (var user in users)
            {
                var roles = await _userManager.GetRolesAsync(user);

                model.Users.Add(new UserManagementItemViewModel
                {
                    Id = user.Id,
                    FullName = user.FullName,
                    Email = user.Email ?? string.Empty,
                    Role = roles.FirstOrDefault() ?? "No Role",
                    IsActive = user.IsActive
                });
            }

            return View(model);
        }

        // ACTIVATE / DEACTIVATE USER
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleStatus(
            string id,
            string? searchTerm)
        {
            if (string.IsNullOrWhiteSpace(id))
                return NotFound();

            var user = await _userManager.FindByIdAsync(id);

            if (user == null)
                return NotFound();

            var currentUserId = _userManager.GetUserId(User);

            // Prevent Admin from deactivating their own account.
            if (user.Id == currentUserId)
            {
                TempData["Error"] =
                    "You cannot deactivate your own account.";

                return RedirectToAction(nameof(Index),
                    new { searchTerm });
            }

            // Prevent deactivation of the last active Admin.
            if (user.IsActive &&
                await _userManager.IsInRoleAsync(user, "Admin"))
            {
                var admins = await _userManager.GetUsersInRoleAsync("Admin");

                var activeAdminCount = admins.Count(admin => admin.IsActive);

                if (activeAdminCount <= 1)
                {
                    TempData["Error"] =
                        "You cannot deactivate the last active Admin.";

                    return RedirectToAction(nameof(Index),
                        new { searchTerm });
                }
            }

            // Change account status.
            user.IsActive = !user.IsActive;

            var result = await _userManager.UpdateAsync(user);

            if (!result.Succeeded)
            {
                TempData["Error"] =
                    "Could not update the user's account status.";

                return RedirectToAction(nameof(Index),
                    new { searchTerm });
            }

            // Invalidate existing login cookies.
            var stampResult =
                await _userManager.UpdateSecurityStampAsync(user);

            if (!stampResult.Succeeded)
            {
                TempData["Error"] =
                    "Account status was updated, but security stamp update failed. Please check the account.";

                return RedirectToAction(nameof(Index),
                    new { searchTerm });
            }

            // RECORD ACTIVITY
            var activity = new ActivityLog
            {
                UserId = currentUserId!,
                Action = user.IsActive
                    ? "Activate User"
                    : "Deactivate User",

                Description = user.IsActive
                    ? $"Admin activated the account of {user.FullName} ({user.Email})."
                    : $"Admin deactivated the account of {user.FullName} ({user.Email}).",

                CreatedAt = DateTime.UtcNow
            };

            _context.ActivityLogs.Add(activity);
            await _context.SaveChangesAsync();

            TempData["Success"] = user.IsActive
                ? $"{user.FullName} has been activated. They can log in again."
                : $"{user.FullName} has been deactivated and their existing login session has been invalidated.";

            return RedirectToAction(nameof(Index),
                new { searchTerm });
        }
    }
}
