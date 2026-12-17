
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using HouseholdBudgetManagement.Data;
using HouseholdBudgetManagement.Models;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews();

var connectionString = builder.Configuration
    .GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("DefaultConnection string not found.");

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseMySql(connectionString, ServerVersion.AutoDetect(connectionString)));

builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
{
    options.Password.RequiredLength = 8;
    options.Password.RequireDigit = true;
    options.Password.RequireUppercase = true;
    options.Password.RequireLowercase = true;
    options.Password.RequireNonAlphanumeric = true;
    options.User.RequireUniqueEmail = true;
})
.AddEntityFrameworkStores<ApplicationDbContext>()
.AddDefaultTokenProviders();

builder.Services.Configure<SecurityStampValidatorOptions>(options =>
{
    options.ValidationInterval = TimeSpan.Zero;
});

builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.AccessDeniedPath = "/Account/AccessDenied";
});

var app = builder.Build();

await DbSeeder.SeedRolesAndCategoriesAsync(app.Services);
await AdminSeeder.CreateAdminAsync(app.Services);

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();

app.UseAuthentication();

// MAINTENANCE MODE MIDDLEWARE
app.Use(async (context, next) =>
{
    var settings = context.RequestServices
        .GetRequiredService<ApplicationDbContext>();

    var systemSettings = await settings.SystemSettings
        .AsNoTracking()
        .FirstOrDefaultAsync();

    bool maintenanceMode = systemSettings?.MaintenanceMode ?? false;

    bool isAdmin = context.User.IsInRole("Admin");

    bool isMaintenancePage =
        context.Request.Path == "/Home/Maintenance";

    // Allow administrators and the login page.
    bool isLoginPage =
        context.Request.Path == "/Account/Login";

    if (maintenanceMode &&
        !isAdmin &&
        !isMaintenancePage &&
        !isLoginPage)
    {
        context.Response.Redirect("/Home/Maintenance");
        return;
    }

    await next();
});

app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
