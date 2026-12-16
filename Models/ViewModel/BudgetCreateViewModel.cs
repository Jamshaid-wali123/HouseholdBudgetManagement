
using System.ComponentModel.DataAnnotations;

namespace HouseholdBudgetManagement.Models.ViewModels
{
	public class BudgetCreateViewModel
	{
		[Range(1, 12)]
		public int Month { get; set; }

		[Range(2000, 2100)]
		public int Year { get; set; }

		public List<BudgetCategoryInputViewModel> Categories { get; set; }
			= new();
	}

	public class BudgetCategoryInputViewModel
	{
		public int CategoryId { get; set; }

		public string CategoryName { get; set; } = "";

		[Range(typeof(decimal), "0", "9999999999999999")]
		public decimal AllocatedAmount { get; set; }

		[Range(typeof(decimal), "0", "9999999999999999")]
		public decimal LowerLimitAmount { get; set; }
	}
}
