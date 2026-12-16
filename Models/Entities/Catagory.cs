
using System.ComponentModel.DataAnnotations;

namespace HouseholdBudgetManagement.Models.Entities
{
    public class Category
    {
        public int Id { get; set; }

        [Required]
        [StringLength(100)]
        public string Name { get; set; } = string.Empty;

        [StringLength(500)]
        public string? Description { get; set; }

        public bool IsActive { get; set; } = true;

        public ICollection<BudgetCategoryAllocation> BudgetAllocations { get; set; }
            = new List<BudgetCategoryAllocation>();

        public ICollection<UserCategoryPermission> UserPermissions { get; set; }
            = new List<UserCategoryPermission>();
    }
}
