
using System.ComponentModel.DataAnnotations;
using HouseholdBudgetManagement.Models;

namespace HouseholdBudgetManagement.Models.Entities
{
    public enum NotificationType
    {
        CategoryLowBalance = 1
    }

    public class Notification
    {
        public int Id { get; set; }

        [Required]
        public string UserId { get; set; } = string.Empty;

        public int BudgetCategoryAllocationId { get; set; }

        [Required]
        [StringLength(500)]
        public string Message { get; set; } = string.Empty;

        public NotificationType Type { get; set; }

        public bool IsRead { get; set; } = false;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public ApplicationUser User { get; set; } = null!;

        public BudgetCategoryAllocation BudgetCategoryAllocation { get; set; }
            = null!;
    }
}
