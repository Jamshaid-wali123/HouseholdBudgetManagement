using HouseholdBudgetManagement.Data;
using HouseholdBudgetManagement.Models;
using HouseholdBudgetManagement.Models.Entities;
using HouseholdBudgetManagement.Models.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace HouseholdBudgetManagement.Controllers
{
    [Authorize]
    public class ProfileController : Controller
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly ApplicationDbContext _context;

        public ProfileController(
            UserManager<ApplicationUser> userManager,
            ApplicationDbContext context)
        {
            _userManager = userManager;
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null)
                return RedirectToAction("Login", "Account");

            var model = new ProfileViewModel
            {
                FullName = user.FullName,
                Email = user.Email ?? string.Empty
            };

            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> Edit()
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null)
                return RedirectToAction("Login", "Account");

            var model = new ProfileViewModel
            {
                FullName = user.FullName,
                Email = user.Email ?? string.Empty
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(ProfileViewModel model)
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null)
                return RedirectToAction("Login", "Account");

            if (!ModelState.IsValid)
                return View(model);

            string oldFullName = user.FullName;
            string oldEmail = user.Email ?? string.Empty;

            string newFullName = model.FullName.Trim();
            string newEmail = model.Email.Trim();

            // Check whether another account already uses this email.
            var existingUser =
                await _userManager.FindByEmailAsync(newEmail);

            if (existingUser != null && existingUser.Id != user.Id)
            {
                ModelState.AddModelError(
                    nameof(model.Email),
                    "This email address is already registered.");

                return View(model);
            }

            // Update username and email when the email changes.
            if (!string.Equals(
                oldEmail,
                newEmail,
                StringComparison.OrdinalIgnoreCase))
            {
                var usernameResult =
                    await _userManager.SetUserNameAsync(user, newEmail);

                if (!usernameResult.Succeeded)
                {
                    foreach (var error in usernameResult.Errors)
                    {
                        ModelState.AddModelError(
                            nameof(model.Email),
                            error.Description);
                    }

                    return View(model);
                }

                var emailResult =
                    await _userManager.SetEmailAsync(user, newEmail);

                if (!emailResult.Succeeded)
                {
                    // Restore the original username if email update fails.
                    await _userManager.SetUserNameAsync(user, oldEmail);

                    foreach (var error in emailResult.Errors)
                    {
                        ModelState.AddModelError(
                            nameof(model.Email),
                            error.Description);
                    }

                    return View(model);
                }
            }

            // Update full name.
            user.FullName = newFullName;

            var updateResult = await _userManager.UpdateAsync(user);

            if (!updateResult.Succeeded)
            {
                foreach (var error in updateResult.Errors)
                {
                    ModelState.AddModelError("", error.Description);
                }

                return View(model);
            }

            // Record profile activity.
            var activity = new ActivityLog
            {
                UserId = user.Id,
                Action = "Update Profile",
                Description =
                    $"Updated profile. Name: '{oldFullName}' to '{newFullName}'. " +
                    $"Email: '{oldEmail}' to '{newEmail}'.",
                CreatedAt = DateTime.UtcNow
            };

            _context.ActivityLogs.Add(activity);
            await _context.SaveChangesAsync();

            TempData["Success"] =
                "Your profile was updated successfully.";

            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public IActionResult ChangePassword()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangePassword(
            ChangePasswordViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            var user = await _userManager.GetUserAsync(User);

            if (user == null)
                return RedirectToAction("Login", "Account");

            var result = await _userManager.ChangePasswordAsync(
                user,
                model.CurrentPassword,
                model.NewPassword);

            if (result.Succeeded)
            {
                var activity = new ActivityLog
                {
                    UserId = user.Id,
                    Action = "Change Password",
                    Description =
                        $"User '{user.FullName}' successfully changed their password.",
                    CreatedAt = DateTime.UtcNow
                };

                _context.ActivityLogs.Add(activity);
                await _context.SaveChangesAsync();

                TempData["Success"] =
                    "Your password was changed successfully.";

                return RedirectToAction(nameof(Index));
            }

            foreach (var error in result.Errors)
                ModelState.AddModelError("", error.Description); 

            return View(model);
        }
    }
}
