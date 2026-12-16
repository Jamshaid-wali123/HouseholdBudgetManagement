
using Microsoft.AspNetCore.Mvc.Rendering;

namespace HouseholdBudgetManagement.Models.ViewModels
{
    public class ExpenseHistoryViewModel
    {
        public int? CategoryId { get; set; }

        public DateTime? StartDate { get; set; }

        public DateTime? EndDate { get; set; }

        public List<SelectListItem> Categories { get; set; } = new();

        public List<ExpenseHistoryItemViewModel> Expenses { get; set; }
            = new();
    }

    public class ExpenseHistoryItemViewModel
    {
        public int Id { get; set; }

        public string CategoryName { get; set; } = string.Empty;

        public string BudgetOwnerName { get; set; } = string.Empty;

        public string CreatedByName { get; set; } = string.Empty;

        public decimal Amount { get; set; }

        public string? Description { get; set; }

        public DateTime ExpenseDate { get; set; }
    }
}
