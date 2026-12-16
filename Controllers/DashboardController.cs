
using HouseholdBudgetManagement.Data;
using HouseholdBudgetManagement.Models;
using HouseholdBudgetManagement.Models.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HouseholdBudgetManagement.Controllers
{
    [Authorize]
    public class DashboardController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public DashboardController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        public async Task<IActionResult> Index()
        {
            var userId = _userManager.GetUserId(User);

            if (userId == null)
                return RedirectToAction("Login", "Account");

            var currentDate = DateTime.Today;

            // Find budgets owned by this user OR budgets
            // where this user has assigned category permissions.
            var allocations = await _context.BudgetCategoryAllocations
                .AsNoTracking()
                .Include(a => a.Category)
                .Include(a => a.Expenses)
                .Include(a => a.MonthlyBudget)
                .Where(a =>
                    a.MonthlyBudget.Month == currentDate.Month &&
                    a.MonthlyBudget.Year == currentDate.Year &&
                    (
                        a.MonthlyBudget.UserId == userId ||
                        _context.UserCategoryPermissions.Any(p =>
                            p.BudgetOwnerId == a.MonthlyBudget.UserId &&
                            p.UserId == userId &&
                            p.CategoryId == a.CategoryId)
                    ))
                .OrderBy(a => a.Category.Name)
                .ToListAsync();

            var model = new DashboardViewModel
            {
                Month = currentDate.Month,
                Year = currentDate.Year
            };

            // Calculate category-wise spending.
            foreach (var allocation in allocations)
            {
                var spent = allocation.Expenses.Sum(e => e.Amount);

                model.Categories.Add(
                    new CategorySpendingViewModel
                    {
                        CategoryName = allocation.Category.Name,
                        AllocatedAmount = allocation.AllocatedAmount,
                        SpentAmount = spent
                    });
            }

            // Calculate dashboard totals.
            model.TotalAllocated = model.Categories
                .Sum(c => c.AllocatedAmount);

            model.TotalSpent = model.Categories
                .Sum(c => c.SpentAmount);

            return View(model);
        }
    }
}
