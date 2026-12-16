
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
    public class MonthlyReportsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public MonthlyReportsController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        public async Task<IActionResult> Index(int? month, int? year)
        {
            var userId = _userManager.GetUserId(User);

            if (userId == null)
                return RedirectToAction("Login", "Account");

            var selectedMonth = month ?? DateTime.Today.Month;
            var selectedYear = year ?? DateTime.Today.Year;

            if (selectedMonth < 1 || selectedMonth > 12 ||
                selectedYear < 2000 || selectedYear > 2100)
            {
                return BadRequest("Invalid month or year.");
            }

            var query = _context.BudgetCategoryAllocations
                .AsNoTracking()
                .Include(a => a.Category)
                .Include(a => a.Expenses)
                .Include(a => a.MonthlyBudget)
                .Where(a =>
                    a.MonthlyBudget.Month == selectedMonth &&
                    a.MonthlyBudget.Year == selectedYear);

            if (!User.IsInRole("Admin"))
            {
                query = query.Where(a =>
                    a.MonthlyBudget.UserId == userId ||
                    _context.UserCategoryPermissions.Any(p =>
                        p.BudgetOwnerId == a.MonthlyBudget.UserId &&
                        p.UserId == userId &&
                        p.CategoryId == a.CategoryId));
            }

            var allocations = await query
                .OrderBy(a => a.Category.Name)
                .ToListAsync();

            var model = new MonthlyReportViewModel
            {
                Month = selectedMonth,
                Year = selectedYear
            };

            foreach (var allocation in allocations)
            {
                var spent = allocation.Expenses.Sum(e => e.Amount);

                model.Categories.Add(new MonthlyCategoryReportViewModel
                {
                    CategoryName = allocation.Category.Name,
                    AllocatedAmount = allocation.AllocatedAmount,
                    SpentAmount = spent
                });
            }

            model.TotalAllocated = model.Categories.Sum(c => c.AllocatedAmount);
            model.TotalSpent = model.Categories.Sum(c => c.SpentAmount);

            return View(model);
        }
    }
}
