
using System.ComponentModel.DataAnnotations;
using HouseholdBudgetManagement.Models;

namespace HouseholdBudgetManagement.Models.Entities
{
    public class MonthlyBudget
    {
        public int Id { get; set; }

        [Required]
        public string UserId { get; set; } = string.Empty;

        public int Month { get; set; }

        public int Year { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public ApplicationUser User { get; set; } = null!;

        public ICollection<BudgetCategoryAllocation> CategoryAllocations { get; set; }
            = new List<BudgetCategoryAllocation>();
    }
}
