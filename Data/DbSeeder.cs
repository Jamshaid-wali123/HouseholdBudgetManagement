
using HouseholdBudgetManagement.Models.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace HouseholdBudgetManagement.Data
{
    public static class DbSeeder
    {
        public static async Task SeedRolesAndCategoriesAsync(
            IServiceProvider services)
        {
            using var scope = services.CreateScope();

            var roleManager = scope.ServiceProvider
                .GetRequiredService<RoleManager<IdentityRole>>();

            var dbContext = scope.ServiceProvider
                .GetRequiredService<ApplicationDbContext>();

            // 1. Create default roles
            string[] roles =
            {
                "Admin",
                "User",
                "GroceryManager",
                "BillsManager",
                "MedicalManager",
                "SchoolManager",
                "TransportationManager",
                "OtherExpensesManager"
            };

            foreach (var role in roles)
            {
                if (!await roleManager.RoleExistsAsync(role))
                {
                    var result = await roleManager.CreateAsync(
                        new IdentityRole(role));

                    if (!result.Succeeded)
                    {
                        throw new Exception(
                            $"Could not create role: {role}. " +
                            string.Join(", ",
                                result.Errors.Select(e => e.Description)));
                    }
                }
            }

            // 2. Create default budget categories
            string[] categories =
            {
                "Groceries",
                "Electricity",
                "Gas",
                "Medical",
                "School Fees",
                "Tuition",
                "Transportation",
                "Other Expenses"
            };

            foreach (var categoryName in categories)
            {
                bool exists = await dbContext.Categories
                    .AnyAsync(c => c.Name == categoryName);

                if (!exists)
                {
                    dbContext.Categories.Add(new Category
                    {
                        Name = categoryName,
                        Description = $"{categoryName} household expenses",
                        IsActive = true
                    });
                }
            }

            await dbContext.SaveChangesAsync();
        }
    }
}
