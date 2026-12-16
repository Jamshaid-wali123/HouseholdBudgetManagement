
using Microsoft.AspNetCore.Mvc.Rendering;

namespace HouseholdBudgetManagement.Models.ViewModels
{
    public class AssignCategoriesViewModel
    {
        public string BudgetOwnerId { get; set; } = string.Empty;

        public string ManagerId { get; set; } = string.Empty;

        public List<int> SelectedCategoryIds { get; set; } = new();

        public List<SelectListItem> BudgetOwners { get; set; } = new();

        public List<SelectListItem> Managers { get; set; } = new();

        public List<CategoryOptionViewModel> Categories { get; set; } = new();
    }

    public class CategoryOptionViewModel
    {
        public int Id { get; set; }

        public string Name { get; set; } = string.Empty;
    }
}
