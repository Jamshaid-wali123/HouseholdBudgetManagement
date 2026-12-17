
using System.ComponentModel.DataAnnotations;

namespace HouseholdBudgetManagement.Models.ViewModels
{
    public class SystemSettingViewModel
    {
        [Required(ErrorMessage = "Application name is required.")]
        [StringLength(100)]
        [Display(Name = "Application Name")]
        public string ApplicationName { get; set; }
            = "Household Budget Management";

        [Required(ErrorMessage = "Currency is required.")]
        [StringLength(10)]
        [Display(Name = "Default Currency")]
        public string Currency { get; set; } = "PKR";

        [Required(ErrorMessage = "Low balance threshold is required.")]
        [Range(0, 999999999, ErrorMessage = "Enter a valid threshold amount.")]
        [Display(Name = "Default Low Balance Threshold")]
        public decimal DefaultLowBalanceThreshold { get; set; } = 1000;

        [Display(Name = "Maintenance Mode")]
        public bool MaintenanceMode { get; set; }
    }
}
