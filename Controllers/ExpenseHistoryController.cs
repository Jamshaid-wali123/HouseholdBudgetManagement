
using HouseholdBudgetManagement.Data;
using HouseholdBudgetManagement.Models;
using HouseholdBudgetManagement.Models.Entities;
using HouseholdBudgetManagement.Models.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace HouseholdBudgetManagement.Controllers
{
    [Authorize]
    public class ExpenseHistoryController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        private readonly string[] _managerRoles =
        {
            "GroceryManager",
            "BillsManager",
            "MedicalManager",
            "SchoolManager",
            "TransportationManager",
            "OtherExpensesManager"
        };

        public ExpenseHistoryController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        [HttpGet]
        public async Task<IActionResult> Index(
            int? categoryId,
            DateTime? startDate,
            DateTime? endDate)
        {
            var userId = _userManager.GetUserId(User);

            if (userId == null)
                return RedirectToAction("Login", "Account");

            if (startDate.HasValue &&
                endDate.HasValue &&
                startDate.Value.Date > endDate.Value.Date)
            {
                ModelState.AddModelError(
                    "",
                    "Start date cannot be later than end date."
                );
            }

            IQueryable<Expense> query = _context.Expenses
                .AsNoTracking()
                .Include(e => e.BudgetCategoryAllocation)
                    .ThenInclude(a => a.Category)
                .Include(e => e.BudgetCategoryAllocation)
                    .ThenInclude(a => a.MonthlyBudget)
                        .ThenInclude(b => b.User)
                .Include(e => e.CreatedByUser);

            // Admin can view all household expenses.
            if (!User.IsInRole("Admin"))
            {
                var isManager = _managerRoles.Any(
                    role => User.IsInRole(role)
                );

                if (isManager)
                {
                    query = query.Where(e =>
                        e.BudgetCategoryAllocation.MonthlyBudget.UserId == userId ||
                        _context.UserCategoryPermissions.Any(p =>
                            p.BudgetOwnerId ==
                                e.BudgetCategoryAllocation.MonthlyBudget.UserId &&
                            p.UserId == userId &&
                            p.CategoryId ==
                                e.BudgetCategoryAllocation.CategoryId)
                    );
                }
                else
                {
                    query = query.Where(e =>
                        e.BudgetCategoryAllocation.MonthlyBudget.UserId == userId
                    );
                }
            }

            var availableCategories = await query
                .Select(e => new
                {
                    Id = e.BudgetCategoryAllocation.CategoryId,
                    Name = e.BudgetCategoryAllocation.Category.Name
                })
                .Distinct()
                .OrderBy(c => c.Name)
                .ToListAsync();

            var model = new ExpenseHistoryViewModel
            {
                CategoryId = categoryId,
                StartDate = startDate,
                EndDate = endDate,

                Categories = availableCategories.Select(c =>
                    new SelectListItem
                    {
                        Value = c.Id.ToString(),
                        Text = c.Name
                    }).ToList()
            };

            if (categoryId.HasValue)
            {
                query = query.Where(e =>
                    e.BudgetCategoryAllocation.CategoryId == categoryId.Value
                );
            }

            if (startDate.HasValue)
            {
                var start = startDate.Value.Date;

                query = query.Where(e =>
                    e.ExpenseDate >= start
                );
            }

            if (endDate.HasValue)
            {
                var end = endDate.Value.Date.AddDays(1);

                query = query.Where(e =>
                    e.ExpenseDate < end
                );
            }

            var expenseRecords = await query
                .OrderByDescending(e => e.ExpenseDate)
                .ThenByDescending(e => e.CreatedAt)
                .ToListAsync();

            model.Expenses = expenseRecords.Select(e =>
                new ExpenseHistoryItemViewModel
                {
                    Id = e.Id,
                    CategoryName =
                        e.BudgetCategoryAllocation.Category.Name,
                    BudgetOwnerName =
                        e.BudgetCategoryAllocation.MonthlyBudget.User.FullName,
                    CreatedByName =
                        e.CreatedByUser.FullName,
                    Amount = e.Amount,
                    Description = e.Description,
                    ExpenseDate = e.ExpenseDate
                })
                .ToList();

            return View(model);
        }

        // Delete an expense.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(
            int id,
            int? categoryId,
            DateTime? startDate,
            DateTime? endDate)
        {
            var userId = _userManager.GetUserId(User);

            if (userId == null)
                return RedirectToAction("Login", "Account");

            var expense = await _context.Expenses
                .Include(e => e.BudgetCategoryAllocation)
                    .ThenInclude(a => a.MonthlyBudget)
                .Include(e => e.BudgetCategoryAllocation)
                    .ThenInclude(a => a.Category)
                .Include(e => e.BudgetCategoryAllocation)
                    .ThenInclude(a => a.Expenses)
                .FirstOrDefaultAsync(e => e.Id == id);

            if (expense == null)
            {
                TempData["Error"] = "Expense not found.";

                return RedirectToAction(
                    nameof(Index),
                    new { categoryId, startDate, endDate }
                );
            }

            var allocation = expense.BudgetCategoryAllocation;
            var budgetOwnerId = allocation.MonthlyBudget.UserId;

            // Check whether the current user can delete this expense.
            var canDelete = User.IsInRole("Admin");

            if (!canDelete)
            {
                var isManager = _managerRoles.Any(
                    role => User.IsInRole(role)
                );

                if (isManager)
                {
                    canDelete =
                        budgetOwnerId == userId ||
                        await _context.UserCategoryPermissions.AnyAsync(p =>
                            p.BudgetOwnerId == budgetOwnerId &&
                            p.UserId == userId &&
                            p.CategoryId == allocation.CategoryId
                        );
                }
                else
                {
                    canDelete = budgetOwnerId == userId;
                }
            }

            if (!canDelete)
                return Forbid();

            // Save expense details before deleting it.
            var deletedAmount = expense.Amount;
            var deletedCategory = allocation.Category.Name;
            var deletedExpenseDate = expense.ExpenseDate;
            var budgetOwnerName = await _context.Users
                .Where(u => u.Id == budgetOwnerId)
                .Select(u => u.FullName)
                .FirstOrDefaultAsync() ?? "Unknown";

            // Calculate the remaining balance after deletion.
            var spentAfterDeletion = allocation.Expenses
                .Where(e => e.Id != expense.Id)
                .Sum(e => e.Amount);

            var remainingAfterDeletion =
                allocation.AllocatedAmount - spentAfterDeletion;

            // Remove the expense.
            _context.Expenses.Remove(expense);

            // If the balance has recovered, remove the old
            // low-balance notification so a future alert can be created.
            if (remainingAfterDeletion > allocation.LowerLimitAmount)
            {
                var oldNotifications = await _context.Notifications
                    .Where(n =>
                        n.BudgetCategoryAllocationId == allocation.Id &&
                        n.Type == NotificationType.CategoryLowBalance
                    )
                    .ToListAsync();

                if (oldNotifications.Any())
                {
                    _context.Notifications.RemoveRange(oldNotifications);
                }
            }

            // RECORD DELETE EXPENSE ACTIVITY
            var activity = new ActivityLog
            {
                UserId = userId,
                Action = "Delete Expense",
                Description =
                    $"Deleted an expense of Rs. {deletedAmount:N2} " +
                    $"under {deletedCategory} for {budgetOwnerName}. " +
                    $"Original expense date: {deletedExpenseDate:dd MMM yyyy}.",
                CreatedAt = DateTime.UtcNow
            };

            _context.ActivityLogs.Add(activity);

            await _context.SaveChangesAsync();

            TempData["Success"] =
                "Expense deleted successfully. The remaining budget has been recalculated.";

            return RedirectToAction(
                nameof(Index),
                new { categoryId, startDate, endDate }
            );
        }
    }
}
