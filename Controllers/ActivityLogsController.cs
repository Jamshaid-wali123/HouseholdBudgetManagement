
using HouseholdBudgetManagement.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HouseholdBudgetManagement.Controllers
{
    [Authorize(Roles = "Admin")]
    public class ActivityLogsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public ActivityLogsController(ApplicationDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> Index(
            string? searchTerm,
            string? selectedAction,
            DateTime? fromDate,
            DateTime? toDate)
        {
            var query = _context.ActivityLogs
                .Include(a => a.User)
                .AsQueryable();

            // Search by user name or email.
            if (!string.IsNullOrWhiteSpace(searchTerm))
            {
                searchTerm = searchTerm.Trim();

                query = query.Where(a =>
                    (a.User != null &&
                     (a.User.FullName.Contains(searchTerm) ||
                      (a.User.Email != null &&
                       a.User.Email.Contains(searchTerm)))));
            }

            // Filter by activity action.
            if (!string.IsNullOrWhiteSpace(selectedAction))
            {
                query = query.Where(a =>
                    a.Action == selectedAction);
            }

            // Filter from date.
            if (fromDate.HasValue)
            {
                var startDate = fromDate.Value.Date;

                query = query.Where(a =>
                    a.CreatedAt >= startDate);
            }

            // Filter through date, including the entire selected day.
            if (toDate.HasValue)
            {
                var endDate = toDate.Value.Date.AddDays(1);

                query = query.Where(a =>
                    a.CreatedAt < endDate);
            }

            // Load available action types for the dropdown.
            ViewBag.ActionTypes = await _context.ActivityLogs
                .Select(a => a.Action)
                .Distinct()
                .OrderBy(a => a)
                .ToListAsync();

            // Preserve selected filter values.
            ViewBag.SearchTerm = searchTerm;
            ViewBag.SelectedAction = selectedAction;
            ViewBag.FromDate = fromDate?.ToString("yyyy-MM-dd");
            ViewBag.ToDate = toDate?.ToString("yyyy-MM-dd");

            // Latest activities first.
            var activities = await query
                .OrderByDescending(a => a.CreatedAt)
                .ToListAsync();

            return View(activities);
        }
    }
}
