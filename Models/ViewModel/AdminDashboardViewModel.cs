
using HouseholdBudgetManagement.Models.Entities;

namespace HouseholdBudgetManagement.Models.ViewModels
{
    public class AdminDashboardViewModel
    {
        public int TotalUsers { get; set; }
        public int ActiveUsers { get; set; }
        public int InactiveUsers { get; set; }
        public int TotalManagers { get; set; }
        public int TotalCategories { get; set; }
        public int TotalBudgets { get; set; }
        public int TotalExpenses { get; set; }

        public List<ActivityLog> RecentActivities { get; set; }
            = new List<ActivityLog>();
    }
}
