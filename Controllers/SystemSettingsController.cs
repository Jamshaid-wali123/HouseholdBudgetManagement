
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
    public class SystemSettingsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public SystemSettingsController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // GET: /SystemSettings
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var setting = await GetOrCreateSettingsAsync();

            var model = new SystemSettingViewModel
            {
                ApplicationName = setting.ApplicationName,
                Currency = setting.Currency,
                DefaultLowBalanceThreshold =
                    setting.DefaultLowBalanceThreshold,
                MaintenanceMode = setting.MaintenanceMode
            };

            return View(model);
        }

        // POST: /SystemSettings/Index
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Index(
            SystemSettingViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            var setting = await GetOrCreateSettingsAsync();

            setting.ApplicationName = model.ApplicationName.Trim();
            setting.Currency = model.Currency.Trim().ToUpper();
            setting.DefaultLowBalanceThreshold =
                model.DefaultLowBalanceThreshold;
            setting.MaintenanceMode = model.MaintenanceMode;
            setting.UpdatedAt = DateTime.UtcNow;

            var userId = _userManager.GetUserId(User);

            if (userId != null)
            {
                _context.ActivityLogs.Add(new ActivityLog
                {
                    UserId = userId,
                    Action = "Update System Settings",
                    Description = "Admin updated system settings.",
                    CreatedAt = DateTime.UtcNow
                });
            }

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] =
                "System settings updated successfully.";

            return RedirectToAction(nameof(Index));
        }

        private async Task<SystemSetting> GetOrCreateSettingsAsync()
        {
            var setting = await _context.SystemSettings
                .FirstOrDefaultAsync();

            if (setting == null)
            {
                setting = new SystemSetting();

                _context.SystemSettings.Add(setting);

                await _context.SaveChangesAsync();
            }

            return setting;
        }
    }
}
