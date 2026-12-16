
namespace HouseholdBudgetManagement.Models.ViewModels
{
    public class MonthlyReportViewModel
    {
        public int Month { get; set; }
        public int Year { get; set; }

        public decimal TotalAllocated { get; set; }
        public decimal TotalSpent { get; set; }

        public decimal RemainingAmount => TotalAllocated - TotalSpent;

        public string MonthName =>
            new DateTime(Year, Month, 1).ToString("MMMM");

        public List<MonthlyCategoryReportViewModel> Categories { get; set; } = new();
    }

    public class MonthlyCategoryReportViewModel
    {
        public string CategoryName { get; set; } = string.Empty;
        public decimal AllocatedAmount { get; set; }
        public decimal SpentAmount { get; set; }

        public decimal RemainingAmount => AllocatedAmount - SpentAmount;
    }
}
