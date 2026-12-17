
using System.ComponentModel.DataAnnotations;

namespace HouseholdBudgetManagement.Models.Entities
{
    public class SystemSetting
    {
        public int Id { get; set; }

        [Required]
        [StringLength(100)]
        public string ApplicationName { get; set; }
            = "Household Budget Management";

        [Required]
        [StringLength(10)]
        public string Currency { get; set; } = "PKR";

        public decimal DefaultLowBalanceThreshold { get; set; }
            = 1000;

        public bool MaintenanceMode { get; set; } = false;

        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    }
}
