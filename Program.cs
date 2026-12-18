
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using HouseholdBudgetManagement.Data;
using HouseholdBudgetManagement.Models;

var builder = WebApplication.CreateBuilder(args);

// MVC Services
builder.Services.AddControllersWithViews();

// Database Connection
var connectionString = builder.Configuration
    .GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException(
        "DefaultConnection string not found."
    );

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseMySql(
        connectionString,
        ServerVersion.AutoDetect(connectionString)
    )
);

// Identity Configuration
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

// Security Stamp Validation
builder.Services.Configure<SecurityStampValidatorOptions>(options =>
{
    options.ValidationInterval = TimeSpan.Zero;
});

// Authentication Cookie Configuration
builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.AccessDeniedPath = "/Account/AccessDenied";
});

var app = builder.Build();

// Database Seeders
await DbSeeder.SeedRolesAndCategoriesAsync(app.Services);
await AdminSeeder.CreateAdminAsync(app.Services);

// Error Handling
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

// Middleware Pipeline
app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseAuthentication();

// Maintenance Mode Middleware
app.Use(async (context, next) =>
{
    var dbContext = context.RequestServices
        .GetRequiredService<ApplicationDbContext>();

    var systemSettings = await dbContext.SystemSettings
        .AsNoTracking()
        .FirstOrDefaultAsync();

    bool maintenanceMode =
        systemSettings?.MaintenanceMode ?? false;

    bool isAdmin = context.User.IsInRole("Admin");

    bool isMaintenancePage =
        context.Request.Path == "/Home/Maintenance";

    bool isLoginPage =
        context.Request.Path == "/Account/Login";

    bool isLogoutPage =
        context.Request.Path == "/Account/Logout";

    if (maintenanceMode &&
        !isAdmin &&
        !isMaintenancePage &&
        !isLoginPage &&
        !isLogoutPage)
    {
        context.Response.Redirect("/Home/Maintenance");
        return;
    }

    await next();
});

app.UseAuthorization();

// Diagnostic Test Endpoint
app.MapGet("/test", () => "APPLICATION IS WORKING");

// Default MVC Route
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}"
);

app.Run();
