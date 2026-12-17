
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
    public class ExpensesController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public ExpensesController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        private async Task<bool> CanAccessAllocationAsync(
            int allocationId,
            string userId)
        {
            var allocation = await _context.BudgetCategoryAllocations
                .AsNoTracking()
                .Include(a => a.MonthlyBudget)
                .FirstOrDefaultAsync(a => a.Id == allocationId);

            if (allocation == null)
                return false;

            if (allocation.MonthlyBudget.UserId == userId)
                return true;

            return await _context.UserCategoryPermissions
                .AnyAsync(p =>
                    p.BudgetOwnerId == allocation.MonthlyBudget.UserId &&
                    p.UserId == userId &&
                    p.CategoryId == allocation.CategoryId);
        }

        private async Task<List<ExpenseAllocationOptionViewModel>>
            GetAvailableAllocationsAsync(string userId)
        {
            var today = DateTime.Today;

            var allocations = await _context.BudgetCategoryAllocations
                .AsNoTracking()
                .Include(a => a.Category)
                .Include(a => a.MonthlyBudget)
                    .ThenInclude(b => b.User)
                .Include(a => a.Expenses)
                .Where(a =>
                    a.MonthlyBudget.Month == today.Month &&
                    a.MonthlyBudget.Year == today.Year &&
                    (
                        a.MonthlyBudget.UserId == userId ||
                        _context.UserCategoryPermissions.Any(p =>
                            p.BudgetOwnerId == a.MonthlyBudget.UserId &&
                            p.UserId == userId &&
                            p.CategoryId == a.CategoryId)
                    ))
                .ToListAsync();

            return allocations.Select(a =>
                new ExpenseAllocationOptionViewModel
                {
                    AllocationId = a.Id,
                    CategoryName =
                        $"{a.Category.Name} - {a.MonthlyBudget.User.FullName}",
                    RemainingAmount =
                        a.AllocatedAmount -
                        a.Expenses.Sum(e => e.Amount)
                })
                .ToList();
        }

        // GET: Expenses/Create
        [HttpGet]
        public async Task<IActionResult> Create()
        {
            var userId = _userManager.GetUserId(User);

            if (userId == null)
                return RedirectToAction("Login", "Account");

            var model = new ExpenseCreateViewModel
            {
                ExpenseDate = DateTime.Today,
                Allocations =
                    await GetAvailableAllocationsAsync(userId)
            };

            return View(model);
        }

        // POST: Expenses/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            ExpenseCreateViewModel model)
        {
            var userId = _userManager.GetUserId(User);

            if (userId == null)
                return RedirectToAction("Login", "Account");

            var allocation = await _context.BudgetCategoryAllocations
                .Include(a => a.MonthlyBudget)
                    .ThenInclude(b => b.User)
                .Include(a => a.Category)
                .Include(a => a.Expenses)
                .FirstOrDefaultAsync(a =>
                    a.Id == model.BudgetCategoryAllocationId);

            if (allocation == null)
            {
                ModelState.AddModelError(
                    "",
                    "Selected category allocation was not found."
                );
            }
            else
            {
                var hasAccess = await CanAccessAllocationAsync(
                    allocation.Id,
                    userId
                );

                if (!hasAccess)
                {
                    ModelState.AddModelError(
                        "",
                        "You do not have permission to add expenses to this category."
                    );
                }
                else
                {
                    if (model.ExpenseDate.Month !=
                            allocation.MonthlyBudget.Month ||
                        model.ExpenseDate.Year !=
                            allocation.MonthlyBudget.Year)
                    {
                        ModelState.AddModelError(
                            nameof(model.ExpenseDate),
                            "Expense date must be within the selected budget month."
                        );
                    }

                    var currentSpent =
                        allocation.Expenses.Sum(e => e.Amount);

                    var remainingAmount =
                        allocation.AllocatedAmount - currentSpent;

                    if (model.Amount <= 0)
                    {
                        ModelState.AddModelError(
                            nameof(model.Amount),
                            "Expense amount must be greater than zero."
                        );
                    }
                    else if (model.Amount > remainingAmount)
                    {
                        ModelState.AddModelError(
                            nameof(model.Amount),
                            $"Expense exceeds the remaining allocation of Rs. {remainingAmount:N2}."
                        );
                    }
                }
            }

            if (!ModelState.IsValid)
            {
                model.Allocations =
                    await GetAvailableAllocationsAsync(userId);

                return View(model);
            }

            var expense = new Expense
            {
                BudgetCategoryAllocationId = allocation!.Id,
                CreatedByUserId = userId,
                Amount = model.Amount,
                Description = model.Description,
                ExpenseDate = model.ExpenseDate.Date,
                CreatedAt = DateTime.UtcNow
            };

            _context.Expenses.Add(expense);

            var remainingAfterExpense =
                allocation.AllocatedAmount -
                allocation.Expenses.Sum(e => e.Amount) -
                model.Amount;

            if (remainingAfterExpense <= allocation.LowerLimitAmount)
            {
                var ownerId = allocation.MonthlyBudget.UserId;

                var notificationExists =
                    await _context.Notifications.AnyAsync(n =>
                        n.UserId == ownerId &&
                        n.BudgetCategoryAllocationId == allocation.Id &&
                        n.Type == NotificationType.CategoryLowBalance);

                if (!notificationExists)
                {
                    var notification = new Notification
                    {
                        UserId = ownerId,
                        BudgetCategoryAllocationId = allocation.Id,
                        Message =
                            $"{allocation.Category.Name} is running low. " +
                            $"Remaining balance: Rs. {remainingAfterExpense:N2}.",
                        Type = NotificationType.CategoryLowBalance,
                        IsRead = false,
                        CreatedAt = DateTime.UtcNow
                    };

                    _context.Notifications.Add(notification);
                }
            }

            // RECORD CREATE EXPENSE ACTIVITY
            var createActivity = new ActivityLog
            {
                UserId = userId,
                Action = "Create Expense",
                Description =
                    $"Added an expense of Rs. {model.Amount:N2} " +
                    $"under {allocation.Category.Name} for " +
                    $"{allocation.MonthlyBudget.User.FullName}. " +
                    $"Expense date: {model.ExpenseDate:dd MMM yyyy}.",
                CreatedAt = DateTime.UtcNow
            };

            _context.ActivityLogs.Add(createActivity);

            await _context.SaveChangesAsync();

            TempData["Success"] =
                "Expense recorded successfully!";

            return RedirectToAction("Index", "Dashboard");
        }

        // GET: Expenses/Edit/5
        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var userId = _userManager.GetUserId(User);

            if (userId == null)
                return RedirectToAction("Login", "Account");

            var expense = await _context.Expenses
                .Include(e => e.BudgetCategoryAllocation)
                    .ThenInclude(a => a.MonthlyBudget)
                .FirstOrDefaultAsync(e => e.Id == id);

            if (expense == null)
                return NotFound();

            var hasAccess = await CanAccessAllocationAsync(
                expense.BudgetCategoryAllocationId,
                userId
            );

            if (!hasAccess)
                return Forbid();

            var model = new ExpenseCreateViewModel
            {
                BudgetCategoryAllocationId =
                    expense.BudgetCategoryAllocationId,
                Amount = expense.Amount,
                Description = expense.Description,
                ExpenseDate = expense.ExpenseDate
            };

            return View(model);
        }

        // POST: Expenses/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            int id,
            ExpenseCreateViewModel model)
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
                return NotFound();

            var hasAccess = await CanAccessAllocationAsync(
                expense.BudgetCategoryAllocationId,
                userId
            );

            if (!hasAccess)
                return Forbid();

            var allocation = expense.BudgetCategoryAllocation;

            // Validate the expense date against its original budget month.
            if (model.ExpenseDate.Month != allocation.MonthlyBudget.Month ||
                model.ExpenseDate.Year != allocation.MonthlyBudget.Year)
            {
                ModelState.AddModelError(
                    nameof(model.ExpenseDate),
                    "Expense date must be within the selected budget month."
                );
            }

            if (model.Amount <= 0)
            {
                ModelState.AddModelError(
                    nameof(model.Amount),
                    "Expense amount must be greater than zero."
                );
            }

            // Exclude the old expense amount when calculating
            // the available amount for the edited expense.
            var spentWithoutCurrentExpense = allocation.Expenses
                .Where(e => e.Id != expense.Id)
                .Sum(e => e.Amount);

            var availableAmount =
                allocation.AllocatedAmount - spentWithoutCurrentExpense;

            if (model.Amount > availableAmount)
            {
                ModelState.AddModelError(
                    nameof(model.Amount),
                    $"The maximum available amount is Rs. {availableAmount:N2}."
                );
            }

            if (!ModelState.IsValid)
                return View(model);

            // Store old amount for the activity description.
            var oldAmount = expense.Amount;

            // Update the expense.
            expense.Amount = model.Amount;
            expense.Description = model.Description;
            expense.ExpenseDate = model.ExpenseDate.Date;

            // Calculate the balance after editing.
            var remainingAfterEdit =
                availableAmount - model.Amount;

            var ownerId = allocation.MonthlyBudget.UserId;

            var existingNotification = await _context.Notifications
                .FirstOrDefaultAsync(n =>
                    n.UserId == ownerId &&
                    n.BudgetCategoryAllocationId == allocation.Id &&
                    n.Type == NotificationType.CategoryLowBalance);

            if (remainingAfterEdit <= allocation.LowerLimitAmount)
            {
                if (existingNotification == null)
                {
                    _context.Notifications.Add(new Notification
                    {
                        UserId = ownerId,
                        BudgetCategoryAllocationId = allocation.Id,
                        Message =
                            $"{allocation.Category.Name} is running low. " +
                            $"Remaining balance: Rs. {remainingAfterEdit:N2}.",
                        Type = NotificationType.CategoryLowBalance,
                        IsRead = false,
                        CreatedAt = DateTime.UtcNow
                    });
                }
                else
                {
                    existingNotification.Message =
                        $"{allocation.Category.Name} is running low. " +
                        $"Remaining balance: Rs. {remainingAfterEdit:N2}.";
                }
            }
            else if (existingNotification != null)
            {
                // Remove the outdated low-balance notification
                // if the category balance is now above its threshold.
                _context.Notifications.Remove(existingNotification);
            }

            // RECORD EDIT EXPENSE ACTIVITY
            var editActivity = new ActivityLog
            {
                UserId = userId,
                Action = "Edit Expense",
                Description =
                    $"Updated an expense under {allocation.Category.Name}. " +
                    $"Previous amount: Rs. {oldAmount:N2}. " +
                    $"New amount: Rs. {model.Amount:N2}. " +
                    $"Budget owner: {allocation.MonthlyBudget.UserId}.",
                CreatedAt = DateTime.UtcNow
            };

            _context.ActivityLogs.Add(editActivity);

            await _context.SaveChangesAsync();

            TempData["Success"] =
                "Expense updated successfully!";

            return RedirectToAction(
                "Index",
                "ExpenseHistory"
            );
        }
    }
}
