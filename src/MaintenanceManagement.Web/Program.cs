using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using MaintenanceManagement.Web.Data;

var builder = WebApplication.CreateBuilder(args);

// Database configuration

builder.Services.AddDbContext<ApplicationDbContext>(
    (services, options) =>
    {
        var configuration = services
            .GetRequiredService<IConfiguration>();

        var environment = services
            .GetRequiredService<IWebHostEnvironment>();

        var connectionString = configuration
            .GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException(
                "Connection string 'DefaultConnection' not found.");

        var sqliteConnection =
            new SqliteConnectionStringBuilder(connectionString);

        sqliteConnection.DataSource = Path.GetFullPath(
            sqliteConnection.DataSource,
            environment.ContentRootPath);

        // Prevent integration tests from using the development database.

        if (environment.IsEnvironment("Testing"))
        {
            var databasePath = sqliteConnection.DataSource;

            var databaseDirectory = Path.TrimEndingDirectorySeparator(
                Path.GetDirectoryName(databasePath)!);

            var temporaryDirectory = Path.TrimEndingDirectorySeparator(
                Path.GetFullPath(Path.GetTempPath()));

            var fileName = Path.GetFileName(databasePath);

            var comparison = OperatingSystem.IsWindows()
                ? StringComparison.OrdinalIgnoreCase
                : StringComparison.Ordinal;

            if (!string.Equals(
                    databaseDirectory,
                    temporaryDirectory,
                    comparison) ||
                !fileName.StartsWith(
                    "imms-test-",
                    StringComparison.Ordinal) ||
                !fileName.EndsWith(
                    ".db",
                    StringComparison.Ordinal))
            {
                throw new InvalidOperationException(
                    "Integration tests must use an isolated temporary database.");
            }
        }

        options.UseSqlite(sqliteConnection.ConnectionString);
    });

builder.Services.AddDatabaseDeveloperPageExceptionFilter();

// Identity configuration

builder.Services.AddDefaultIdentity<IdentityUser>(options =>
{
    options.SignIn.RequireConfirmedAccount = false;

    options.User.RequireUniqueEmail = true;

    options.Password.RequiredLength = 8;
    options.Password.RequireDigit = true;
    options.Password.RequireLowercase = true;
    options.Password.RequireUppercase = true;
    options.Password.RequireNonAlphanumeric = true;

    options.Lockout.DefaultLockoutTimeSpan =
        TimeSpan.FromMinutes(5);

    options.Lockout.MaxFailedAccessAttempts = 5;
    options.Lockout.AllowedForNewUsers = true;
})
.AddRoles<IdentityRole>()
.AddEntityFrameworkStores<ApplicationDbContext>();

builder.Services.AddControllersWithViews();

var app = builder.Build();

// Database initialization and identity seeding

using (var scope = app.Services.CreateScope())
{
    var dbContext = scope.ServiceProvider
        .GetRequiredService<ApplicationDbContext>();

    app.Logger.LogInformation(
        "SQLite database location: {DatabasePath}",
        dbContext.Database.GetDbConnection().DataSource);

    if (app.Environment.IsDevelopment() ||
        app.Environment.IsEnvironment("Testing"))
    {
        await dbContext.Database.MigrateAsync();
    }

    await IdentitySeeder.SeedRolesAsync(
        scope.ServiceProvider);

    if (app.Environment.IsDevelopment() ||
        app.Environment.IsEnvironment("Testing"))
    {
        await IdentitySeeder.SeedAdminAsync(
            scope.ServiceProvider,
            app.Configuration);
    }
}

// HTTP request pipeline

if (app.Environment.IsDevelopment())
{
    app.UseMigrationsEndPoint();
}
else
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();

app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.MapRazorPages()
    .WithStaticAssets();

app.Run();

public partial class Program
{
}