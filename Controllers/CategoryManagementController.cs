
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
    public class CategoryManagementController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public CategoryManagementController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // GET: /CategoryManagement
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var categories = await _context.Categories
                .OrderBy(c => c.Name)
                .Select(c => new CategoryManagementViewModel
                {
                    Id = c.Id,
                    Name = c.Name,
                    Description = c.Description,
                    IsActive = c.IsActive
                })
                .ToListAsync();

            return View(categories);
        }

        // GET: /CategoryManagement/Create
        [HttpGet]
        public IActionResult Create()
        {
            return View(new CategoryManagementViewModel());
        }

        // POST: /CategoryManagement/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            CategoryManagementViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            bool exists = await _context.Categories
                .AnyAsync(c => c.Name.ToLower() == model.Name.Trim().ToLower());

            if (exists)
            {
                ModelState.AddModelError(
                    nameof(model.Name),
                    "A category with this name already exists.");

                return View(model);
            }

            var category = new Category
            {
                Name = model.Name.Trim(),
                Description = model.Description?.Trim(),
                IsActive = true
            };

            _context.Categories.Add(category);

            await RecordActivityAsync(
                "Create Category",
                $"Created category: {category.Name}");

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Category created successfully.";

            return RedirectToAction(nameof(Index));
        }

        // GET: /CategoryManagement/Edit/5
        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var category = await _context.Categories.FindAsync(id);

            if (category == null)
                return NotFound();

            var model = new CategoryManagementViewModel
            {
                Id = category.Id,
                Name = category.Name,
                Description = category.Description,
                IsActive = category.IsActive
            };

            return View(model);
        }

        // POST: /CategoryManagement/Edit
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            CategoryManagementViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            var category = await _context.Categories.FindAsync(model.Id);

            if (category == null)
                return NotFound();

            bool duplicate = await _context.Categories
                .AnyAsync(c =>
                    c.Id != model.Id &&
                    c.Name.ToLower() == model.Name.Trim().ToLower());

            if (duplicate)
            {
                ModelState.AddModelError(
                    nameof(model.Name),
                    "Another category already uses this name.");

                return View(model);
            }

            string oldName = category.Name;

            category.Name = model.Name.Trim();
            category.Description = model.Description?.Trim();

            await RecordActivityAsync(
                "Edit Category",
                $"Updated category from '{oldName}' to '{category.Name}'.");

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Category updated successfully.";

            return RedirectToAction(nameof(Index));
        }

        // POST: /CategoryManagement/ToggleStatus/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleStatus(int id)
        {
            var category = await _context.Categories.FindAsync(id);

            if (category == null)
                return NotFound();

            category.IsActive = !category.IsActive;

            string action = category.IsActive
                ? "Activate Category"
                : "Deactivate Category";

            await RecordActivityAsync(
                action,
                $"{action}: {category.Name}");

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = category.IsActive
                ? "Category activated successfully."
                : "Category deactivated successfully.";

            return RedirectToAction(nameof(Index));
        }

        private async Task RecordActivityAsync(
            string action,
            string description)
        {
            var userId = _userManager.GetUserId(User);

            if (userId == null)
                return;

            _context.ActivityLogs.Add(new ActivityLog
            {
                UserId = userId,
                Action = action,
                Description = description,
                CreatedAt = DateTime.UtcNow
            });
        }
    }
}
