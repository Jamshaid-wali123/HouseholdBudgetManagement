
using System.ComponentModel.DataAnnotations;
using HouseholdBudgetManagement.Models;

namespace HouseholdBudgetManagement.Models.Entities
{
    public class Expense
    {
        public int Id { get; set; }

        public int BudgetCategoryAllocationId { get; set; }

        [Required]
        public string CreatedByUserId { get; set; } = string.Empty;

        public decimal Amount { get; set; }

        [StringLength(500)]
        public string? Description { get; set; }

        public DateTime ExpenseDate { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public BudgetCategoryAllocation BudgetCategoryAllocation { get; set; }
            = null!;

        public ApplicationUser CreatedByUser { get; set; } = null!;
    }
}
