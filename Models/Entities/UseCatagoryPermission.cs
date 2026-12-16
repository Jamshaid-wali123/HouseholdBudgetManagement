
using System.ComponentModel.DataAnnotations;
using HouseholdBudgetManagement.Models;

namespace HouseholdBudgetManagement.Models.Entities
{
    public class UserCategoryPermission
    {
        public int Id { get; set; }

        [Required]
        public string BudgetOwnerId { get; set; } = string.Empty;

        [Required]
        public string UserId { get; set; } = string.Empty;

        public int CategoryId { get; set; }

        public ApplicationUser BudgetOwner { get; set; } = null!;

        public ApplicationUser User { get; set; } = null!;

        public Category Category { get; set; } = null!;
    }
}
