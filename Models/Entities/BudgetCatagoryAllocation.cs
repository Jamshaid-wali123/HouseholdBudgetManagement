
namespace HouseholdBudgetManagement.Models.Entities
{
    public class BudgetCategoryAllocation
    {
        public int Id { get; set; }

        public int MonthlyBudgetId { get; set; }

        public int CategoryId { get; set; }

        public decimal AllocatedAmount { get; set; }

        public decimal LowerLimitAmount { get; set; }

        public MonthlyBudget MonthlyBudget { get; set; } = null!;

        public Category Category { get; set; } = null!;

        public ICollection<Expense> Expenses { get; set; }
            = new List<Expense>();

        public ICollection<Notification> Notifications { get; set; }
            = new List<Notification>();
    }
}
