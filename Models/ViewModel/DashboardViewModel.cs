
namespace HouseholdBudgetManagement.Models.ViewModels
{
    public class DashboardViewModel
    {
        public int Month { get; set; }
        public int Year { get; set; }

        public decimal TotalAllocated { get; set; }
        public decimal TotalSpent { get; set; }

        public decimal Remaining =>
            TotalAllocated - TotalSpent;

        public List<CategorySpendingViewModel> Categories { get; set; }
            = new();
    }

    public class CategorySpendingViewModel
    {
        public string CategoryName { get; set; } = "";

        public decimal AllocatedAmount { get; set; }
        public decimal SpentAmount { get; set; }

        public decimal Remaining =>
            AllocatedAmount - SpentAmount;
    }
}
