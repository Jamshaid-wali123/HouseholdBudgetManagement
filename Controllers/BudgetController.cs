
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
    [Authorize]
    public class BudgetController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public BudgetController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // CREATE MONTHLY BUDGET

        [HttpGet]
        public async Task<IActionResult> Create()
        {
            var categories = await _context.Categories
                .Where(c => c.IsActive)
                .OrderBy(c => c.Name)
                .ToListAsync();

            var settings = await _context.SystemSettings
                .FirstOrDefaultAsync();

            decimal defaultThreshold =
                settings?.DefaultLowBalanceThreshold ?? 1000m;

            var model = new BudgetCreateViewModel
            {
                Month = DateTime.Today.Month,
                Year = DateTime.Today.Year,

                Categories = categories.Select(c =>
                    new BudgetCategoryInputViewModel
                    {
                        CategoryId = c.Id,
                        CategoryName = c.Name,
                        AllocatedAmount = 0,
                        LowerLimitAmount = defaultThreshold
                    }).ToList()
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            BudgetCreateViewModel model)
        {
            var userId = _userManager.GetUserId(User);

            if (userId == null)
                return RedirectToAction("Login", "Account");

            var categories = await _context.Categories
                .Where(c => c.IsActive)
                .OrderBy(c => c.Name)
                .ToListAsync();

            if (model.Categories == null ||
                model.Categories.Count != categories.Count ||
                model.Categories.Select(c => c.CategoryId)
                    .Distinct().Count() != model.Categories.Count ||
                model.Categories.Any(c =>
                    !categories.Any(db => db.Id == c.CategoryId)))
            {
                ModelState.AddModelError(
                    "",
                    "Invalid category information.");
            }

            // VALIDATE LOWER LIMIT
            if (model.Categories != null)
            {
                foreach (var item in model.Categories)
                {
                    if (item.LowerLimitAmount > item.AllocatedAmount)
                    {
                        ModelState.AddModelError(
                            "",
                            $"Category: {item.CategoryName}. " +
                            $"Allocated Amount: Rs. {item.AllocatedAmount:N2}. " +
                            $"Lower Limit: Rs. {item.LowerLimitAmount:N2}. " +
                            "Lower limit cannot exceed allocated amount.");
                    }
                }
            }

            bool alreadyExists = await _context.MonthlyBudgets.AnyAsync(b =>
                b.UserId == userId &&
                b.Month == model.Month &&
                b.Year == model.Year);

            if (alreadyExists)
            {
                ModelState.AddModelError(
                    "",
                    "A budget already exists for this month and year.");
            }

            if (!ModelState.IsValid)
            {
                if (model.Categories != null)
                {
                    foreach (var item in model.Categories)
                    {
                        item.CategoryName = categories
                            .FirstOrDefault(c =>
                                c.Id == item.CategoryId)?.Name ?? "";
                    }
                }

                return View(model);
            }

            var budget = new MonthlyBudget
            {
                UserId = userId,
                Month = model.Month,
                Year = model.Year,
                CreatedAt = DateTime.UtcNow
            };

            foreach (var item in model.Categories!)
            {
                budget.CategoryAllocations.Add(
                    new BudgetCategoryAllocation
                    {
                        CategoryId = item.CategoryId,
                        AllocatedAmount = item.AllocatedAmount,
                        LowerLimitAmount = item.LowerLimitAmount
                    });
            }

            _context.MonthlyBudgets.Add(budget);
            await _context.SaveChangesAsync();

            var activity = new ActivityLog
            {
                UserId = userId,
                Action = "Create Budget",
                Description =
                    $"Created monthly budget for {new DateTime(model.Year, model.Month, 1):MMMM yyyy}.",
                CreatedAt = DateTime.UtcNow
            };

            _context.ActivityLogs.Add(activity);
            await _context.SaveChangesAsync();

            TempData["Success"] =
                "Monthly budget created successfully!";

            return RedirectToAction("Index", "Dashboard");
        }

        // EDIT EXISTING MONTHLY BUDGET

        [HttpGet]
        public async Task<IActionResult> Edit(
            int? month,
            int? year)
        {
            var userId = _userManager.GetUserId(User);

            if (userId == null)
                return RedirectToAction("Login", "Account");

            int selectedMonth = month ?? DateTime.Today.Month;
            int selectedYear = year ?? DateTime.Today.Year;

            var budget = await _context.MonthlyBudgets
                .Include(b => b.CategoryAllocations)
                    .ThenInclude(a => a.Category)
                .FirstOrDefaultAsync(b =>
                    b.UserId == userId &&
                    b.Month == selectedMonth &&
                    b.Year == selectedYear);

            if (budget == null)
                return NotFound(
                    "Your monthly budget was not found.");

            var model = new BudgetCreateViewModel
            {
                Month = budget.Month,
                Year = budget.Year,

                Categories = budget.CategoryAllocations
                    .Select(a => new BudgetCategoryInputViewModel
                    {
                        CategoryId = a.CategoryId,
                        CategoryName = a.Category.Name,
                        AllocatedAmount = a.AllocatedAmount,
                        LowerLimitAmount = a.LowerLimitAmount
                    })
                    .OrderBy(c => c.CategoryName)
                    .ToList()
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            BudgetCreateViewModel model)
        {
            var userId = _userManager.GetUserId(User);

            if (userId == null)
                return RedirectToAction("Login", "Account");

            var budget = await _context.MonthlyBudgets
                .Include(b => b.CategoryAllocations)
                    .ThenInclude(a => a.Expenses)
                .Include(b => b.CategoryAllocations)
                    .ThenInclude(a => a.Category)
                .FirstOrDefaultAsync(b =>
                    b.UserId == userId &&
                    b.Month == model.Month &&
                    b.Year == model.Year);

            if (budget == null)
                return NotFound(
                    "Your monthly budget was not found.");

            var categories = await _context.Categories
                .Where(c => c.IsActive)
                .OrderBy(c => c.Name)
                .ToListAsync();

            if (model.Categories == null ||
                model.Categories.Count != budget.CategoryAllocations.Count ||
                model.Categories.Select(c => c.CategoryId)
                    .Distinct().Count() != model.Categories.Count ||
                model.Categories.Any(c =>
                    !budget.CategoryAllocations.Any(a =>
                        a.CategoryId == c.CategoryId)))
            {
                ModelState.AddModelError(
                    "",
                    "Invalid category information.");
            }

            if (model.Categories != null)
            {
                foreach (var item in model.Categories)
                {
                    var allocation = budget.CategoryAllocations
                        .FirstOrDefault(a =>
                            a.CategoryId == item.CategoryId);

                    if (allocation == null)
                        continue;

                    decimal alreadySpent =
                        allocation.Expenses.Sum(e => e.Amount);

                    if (item.AllocatedAmount < alreadySpent)
                    {
                        ModelState.AddModelError(
                            "",
                            $"The allocation for {allocation.Category.Name} " +
                            $"cannot be less than its existing expenses " +
                            $"(Rs. {alreadySpent:N2}).");
                    }

                    if (item.LowerLimitAmount > item.AllocatedAmount)
                    {
                        ModelState.AddModelError(
                            "",
                            $"Category: {allocation.Category.Name}. " +
                            $"Allocated Amount: Rs. {item.AllocatedAmount:N2}. " +
                            $"Lower Limit: Rs. {item.LowerLimitAmount:N2}. " +
                            "Lower limit cannot exceed allocated amount.");
                    }
                }
            }

            if (!ModelState.IsValid)
            {
                if (model.Categories != null)
                {
                    foreach (var item in model.Categories)
                    {
                        item.CategoryName = categories
                            .FirstOrDefault(c =>
                                c.Id == item.CategoryId)?.Name ?? "";
                    }
                }

                return View(model);
            }

            foreach (var item in model.Categories!)
            {
                var allocation = budget.CategoryAllocations
                    .First(a =>
                        a.CategoryId == item.CategoryId);

                allocation.AllocatedAmount =
                    item.AllocatedAmount;

                allocation.LowerLimitAmount =
                    item.LowerLimitAmount;
            }

            await _context.SaveChangesAsync();

            var activity = new ActivityLog
            {
                UserId = userId,
                Action = "Edit Budget",
                Description =
                    $"Updated monthly budget for {new DateTime(model.Year, model.Month, 1):MMMM yyyy}.",
                CreatedAt = DateTime.UtcNow
            };

            _context.ActivityLogs.Add(activity);
            await _context.SaveChangesAsync();

            TempData["Success"] =
                "Monthly budget updated successfully!";

            return RedirectToAction("Index", "Dashboard");
        }
    }
}
