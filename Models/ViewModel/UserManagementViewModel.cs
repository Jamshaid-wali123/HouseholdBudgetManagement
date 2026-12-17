
namespace HouseholdBudgetManagement.Models.ViewModels
{
    public class UserManagementViewModel
    {
        public string? SearchTerm { get; set; }

        public List<UserManagementItemViewModel> Users { get; set; }
            = new();
    }

    public class UserManagementItemViewModel
    {
        public string Id { get; set; } = string.Empty;

        public string FullName { get; set; } = string.Empty;

        public string Email { get; set; } = string.Empty;

        public string Role { get; set; } = string.Empty;

        public bool IsActive { get; set; }
    }
}
