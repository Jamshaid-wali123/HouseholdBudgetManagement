
using System.ComponentModel.DataAnnotations;

namespace HouseholdBudgetManagement.Models.ViewModels
{
    public class ExpenseCreateViewModel
    {
        [Required]
        public int BudgetCategoryAllocationId { get; set; }

        [Range(typeof(decimal), "0.01", "9999999999999999",
            ErrorMessage = "Expense amount must be greater than zero.")]
        public decimal Amount { get; set; }

        [StringLength(500)]
        public string? Description { get; set; }

        [Required]
        [DataType(DataType.Date)]
        public DateTime ExpenseDate { get; set; } = DateTime.Today;

        public List<ExpenseAllocationOptionViewModel> Allocations { get; set; }
            = new();
    }

    public class ExpenseAllocationOptionViewModel
    {
        public int AllocationId { get; set; }
        public string CategoryName { get; set; } = "";
        public decimal RemainingAmount { get; set; }
    }
}
