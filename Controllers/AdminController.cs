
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
    [Authorize(Roles = "Admin")]
    public class AdminController : Controller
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

        public AdminController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // ADMIN DASHBOARD
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var allManagerIds = new HashSet<string>();

            foreach (var role in _managerRoles)
            {
                var users = await _userManager.GetUsersInRoleAsync(role);

                foreach (var user in users)
                {
                    allManagerIds.Add(user.Id);
                }
            }

            var model = new AdminDashboardViewModel
            {
                TotalUsers = await _userManager.Users.CountAsync(),
                TotalManagers = allManagerIds.Count,
                TotalCategories = await _context.Categories.CountAsync(),
                TotalBudgets = await _context.MonthlyBudgets.CountAsync(),
                TotalExpenses = await _context.Expenses.CountAsync()
            };

            return View(model);
        }

        // CREATE MANAGER - GET
        [HttpGet]
        public IActionResult CreateManager()
        {
            var model = new CreateManagerViewModel
            {
                AvailableRoles = _managerRoles.ToList()
            };

            return View(model);
        }

        // CREATE MANAGER - POST
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateManager(
            CreateManagerViewModel model)
        {
            model.AvailableRoles = _managerRoles.ToList();

            if (!_managerRoles.Contains(model.SelectedRole))
            {
                ModelState.AddModelError(
                    nameof(model.SelectedRole),
                    "Please select a valid manager role."
                );
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var email = model.Email.Trim();

            var existingUser =
                await _userManager.FindByEmailAsync(email);

            if (existingUser != null)
            {
                ModelState.AddModelError(
                    nameof(model.Email),
                    "This email address is already registered."
                );

                return View(model);
            }

            var manager = new ApplicationUser
            {
                FullName = model.FullName.Trim(),
                UserName = email,
                Email = email,
                EmailConfirmed = true
            };

            var createResult = await _userManager.CreateAsync(
                manager,
                model.Password
            );

            if (!createResult.Succeeded)
            {
                foreach (var error in createResult.Errors)
                {
                    ModelState.AddModelError("", error.Description);
                }

                return View(model);
            }

            var roleResult = await _userManager.AddToRoleAsync(
                manager,
                model.SelectedRole
            );

            if (!roleResult.Succeeded)
            {
                await _userManager.DeleteAsync(manager);

                foreach (var error in roleResult.Errors)
                {
                    ModelState.AddModelError("", error.Description);
                }

                return View(model);
            }

            TempData["Success"] =
                "Manager account created successfully!";

            return RedirectToAction(nameof(Index));
        }

        // ASSIGN CATEGORIES - GET
        [HttpGet]
        public async Task<IActionResult> AssignCategories()
        {
            var model = new AssignCategoriesViewModel();

            await PopulateAssignmentListsAsync(model);

            return View(model);
        }

        // ASSIGN CATEGORIES - POST
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AssignCategories(
            AssignCategoriesViewModel model)
        {
            await PopulateAssignmentListsAsync(model);

            // Validate budget owner.
            var validOwner = model.BudgetOwners.Any(
                u => u.Value == model.BudgetOwnerId
            );

            if (!validOwner)
            {
                ModelState.AddModelError(
                    nameof(model.BudgetOwnerId),
                    "Please select a valid household budget owner."
                );
            }

            // Validate manager.
            var validManager = model.Managers.Any(
                u => u.Value == model.ManagerId
            );

            if (!validManager)
            {
                ModelState.AddModelError(
                    nameof(model.ManagerId),
                    "Please select a valid manager account."
                );
            }

            // Remove duplicate category IDs.
            var selectedIds = model.SelectedCategoryIds
                .Distinct()
                .ToList();

            // Validate selected categories.
            var validCategoryIds = await _context.Categories
                .Where(c =>
                    c.IsActive &&
                    selectedIds.Contains(c.Id))
                .Select(c => c.Id)
                .ToListAsync();

            if (selectedIds.Count == 0)
            {
                ModelState.AddModelError(
                    nameof(model.SelectedCategoryIds),
                    "Please select at least one category."
                );
            }
            else if (validCategoryIds.Count != selectedIds.Count)
            {
                ModelState.AddModelError(
                    nameof(model.SelectedCategoryIds),
                    "One or more selected categories are invalid."
                );
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            // Find existing permissions for this owner and manager.
            var existingPermissions =
                await _context.UserCategoryPermissions
                    .Where(p =>
                        p.BudgetOwnerId == model.BudgetOwnerId &&
                        p.UserId == model.ManagerId)
                    .ToListAsync();

            // Replace previous assignments with new selections.
            _context.UserCategoryPermissions.RemoveRange(
                existingPermissions
            );

            foreach (var categoryId in selectedIds)
            {
                var permission = new UserCategoryPermission
                {
                    BudgetOwnerId = model.BudgetOwnerId,
                    UserId = model.ManagerId,
                    CategoryId = categoryId
                };

                _context.UserCategoryPermissions.Add(permission);
            }

            await _context.SaveChangesAsync();

            TempData["Success"] =
                "Categories assigned to the manager successfully!";

            return RedirectToAction(nameof(Index));
        }

        // LOAD DROPDOWN LISTS AND CATEGORIES
        private async Task PopulateAssignmentListsAsync(
            AssignCategoriesViewModel model)
        {
            // Load household budget owners.
            var budgetOwnerIds = await _context.MonthlyBudgets
                .Select(b => b.UserId)
                .Distinct()
                .ToListAsync();

            var owners = await _userManager.Users
                .Where(u => budgetOwnerIds.Contains(u.Id))
                .OrderBy(u => u.FullName)
                .ToListAsync();

            model.BudgetOwners = owners.Select(u =>
                new SelectListItem
                {
                    Value = u.Id,
                    Text = $"{u.FullName} | {u.Email}"
                }).ToList();

            // Find all manager accounts.
            var managerIds = new HashSet<string>();

            foreach (var role in _managerRoles)
            {
                var users = await _userManager.GetUsersInRoleAsync(role);

                foreach (var user in users)
                {
                    managerIds.Add(user.Id);
                }
            }

            var managers = await _userManager.Users
                .Where(u => managerIds.Contains(u.Id))
                .OrderBy(u => u.FullName)
                .ToListAsync();

            // Display role, name and email together.
            model.Managers = new List<SelectListItem>();

            foreach (var manager in managers)
            {
                var roles = await _userManager.GetRolesAsync(manager);

                var managerRole = roles.FirstOrDefault(
                    role => _managerRoles.Contains(role)
                );

                model.Managers.Add(new SelectListItem
                {
                    Value = manager.Id,
                    Text =
                        $"{managerRole} | {manager.FullName} | {manager.Email}"
                });
            }

            // Load active expense categories.
            model.Categories = await _context.Categories
                .Where(c => c.IsActive)
                .OrderBy(c => c.Name)
                .Select(c => new CategoryOptionViewModel
                {
                    Id = c.Id,
                    Name = c.Name
                })
                .ToListAsync();
        }
    }
}
