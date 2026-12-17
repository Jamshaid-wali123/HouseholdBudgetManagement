
using HouseholdBudgetManagement.Models;
using HouseholdBudgetManagement.Models.Entities;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace HouseholdBudgetManagement.Data
{
    public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
    {
        public ApplicationDbContext(
            DbContextOptions<ApplicationDbContext> options
        ) : base(options)
        {
        }

        // Application database tables
        public DbSet<Category> Categories { get; set; }

        public DbSet<MonthlyBudget> MonthlyBudgets { get; set; }

        public DbSet<BudgetCategoryAllocation> BudgetCategoryAllocations { get; set; }

        public DbSet<Expense> Expenses { get; set; }

        public DbSet<UserCategoryPermission> UserCategoryPermissions { get; set; }

        public DbSet<Notification> Notifications { get; set; }

        public DbSet<ActivityLog> ActivityLogs { get; set; }

        // System Settings
        public DbSet<SystemSetting> SystemSettings { get; set; }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            // CATEGORY
            builder.Entity<Category>(entity =>
            {
                entity.HasKey(c => c.Id);

                entity.Property(c => c.Name)
                    .IsRequired()
                    .HasMaxLength(100);

                entity.Property(c => c.Description)
                    .HasMaxLength(500);
            });

            // MONTHLY BUDGET
            builder.Entity<MonthlyBudget>(entity =>
            {
                entity.HasKey(b => b.Id);

                entity.HasIndex(b => new
                {
                    b.UserId,
                    b.Year,
                    b.Month
                }).IsUnique();

                entity.HasOne(b => b.User)
                    .WithMany()
                    .HasForeignKey(b => b.UserId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            // CATEGORY ALLOCATION
            builder.Entity<BudgetCategoryAllocation>(entity =>
            {
                entity.HasKey(a => a.Id);

                entity.Property(a => a.AllocatedAmount)
                    .HasPrecision(18, 2);

                entity.Property(a => a.LowerLimitAmount)
                    .HasPrecision(18, 2);

                entity.HasIndex(a => new
                {
                    a.MonthlyBudgetId,
                    a.CategoryId
                }).IsUnique();

                entity.HasOne(a => a.MonthlyBudget)
                    .WithMany(b => b.CategoryAllocations)
                    .HasForeignKey(a => a.MonthlyBudgetId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(a => a.Category)
                    .WithMany(c => c.BudgetAllocations)
                    .HasForeignKey(a => a.CategoryId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            // EXPENSE
            builder.Entity<Expense>(entity =>
            {
                entity.HasKey(e => e.Id);

                entity.Property(e => e.Amount)
                    .HasPrecision(18, 2);

                entity.Property(e => e.Description)
                    .HasMaxLength(500);

                entity.HasOne(e => e.BudgetCategoryAllocation)
                    .WithMany(a => a.Expenses)
                    .HasForeignKey(e => e.BudgetCategoryAllocationId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(e => e.CreatedByUser)
                    .WithMany()
                    .HasForeignKey(e => e.CreatedByUserId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            // USER CATEGORY PERMISSION
            builder.Entity<UserCategoryPermission>(entity =>
            {
                entity.HasKey(p => p.Id);

                entity.HasIndex(p => new
                {
                    p.BudgetOwnerId,
                    p.UserId,
                    p.CategoryId
                }).IsUnique();

                entity.HasOne(p => p.BudgetOwner)
                    .WithMany()
                    .HasForeignKey(p => p.BudgetOwnerId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(p => p.User)
                    .WithMany()
                    .HasForeignKey(p => p.UserId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(p => p.Category)
                    .WithMany(c => c.UserPermissions)
                    .HasForeignKey(p => p.CategoryId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            // NOTIFICATION
            builder.Entity<Notification>(entity =>
            {
                entity.HasKey(n => n.Id);

                entity.Property(n => n.Message)
                    .IsRequired()
                    .HasMaxLength(500);

                entity.HasIndex(n => new
                {
                    n.UserId,
                    n.BudgetCategoryAllocationId,
                    n.Type
                }).IsUnique();

                entity.HasOne(n => n.User)
                    .WithMany()
                    .HasForeignKey(n => n.UserId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(n => n.BudgetCategoryAllocation)
                    .WithMany(a => a.Notifications)
                    .HasForeignKey(n => n.BudgetCategoryAllocationId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            // ACTIVITY LOG
            builder.Entity<ActivityLog>(entity =>
            {
                entity.HasKey(a => a.Id);

                entity.Property(a => a.Action)
                    .IsRequired()
                    .HasMaxLength(100);

                entity.Property(a => a.Description)
                    .IsRequired()
                    .HasMaxLength(500);

                entity.HasOne(a => a.User)
                    .WithMany()
                    .HasForeignKey(a => a.UserId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            // SYSTEM SETTINGS
            builder.Entity<SystemSetting>(entity =>
            {
                entity.HasKey(s => s.Id);

                entity.Property(s => s.ApplicationName)
                    .IsRequired()
                    .HasMaxLength(100);

                entity.Property(s => s.Currency)
                    .IsRequired()
                    .HasMaxLength(10);

                entity.Property(s => s.DefaultLowBalanceThreshold)
                    .HasPrecision(18, 2);
            });
        }
    }
}
