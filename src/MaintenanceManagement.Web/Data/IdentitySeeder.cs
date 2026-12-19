using Microsoft.AspNetCore.Identity;
using MaintenanceManagement.Web.Models;

namespace MaintenanceManagement.Web.Data;

public static class IdentitySeeder
{
    public static async Task SeedRolesAsync(IServiceProvider services)
    {
        var roleManager =
            services.GetRequiredService<RoleManager<IdentityRole>>();

        string[] roles =
        {
            AppRoles.Administrator,
            AppRoles.Technician
        };

        foreach (var role in roles)
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                var result = await roleManager.CreateAsync(
                    new IdentityRole(role));

                if (!result.Succeeded)
                {
                    throw new InvalidOperationException(
                        $"Failed to create role: {role}");
                }
            }
        }
    }

    public static async Task SeedAdminAsync(
        IServiceProvider services,
        IConfiguration configuration)
    {
        var userManager =
            services.GetRequiredService<UserManager<IdentityUser>>();

        var email = configuration["Admin:Email"];
        var password = configuration["Admin:Password"];

        if (string.IsNullOrWhiteSpace(email) ||
            string.IsNullOrWhiteSpace(password))
        {
            return;
        }

        var admin = await userManager.FindByEmailAsync(email);

        if (admin == null)
        {
            admin = new IdentityUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true
            };

            var result = await userManager.CreateAsync(admin, password);

            if (!result.Succeeded)
            {
                throw new InvalidOperationException(
                    "Failed to create administrator account.");
            }
        }
        else if (!await userManager.IsInRoleAsync(
            admin, AppRoles.Administrator))
        {
            throw new InvalidOperationException(
                "Administrator email is already in use.");
        }

        if (!await userManager.IsInRoleAsync(
            admin, AppRoles.Administrator))
        {
            var result = await userManager.AddToRoleAsync(
                admin, AppRoles.Administrator);

            if (!result.Succeeded)
            {
                throw new InvalidOperationException(
                    "Failed to assign administrator role.");
            }
        }
    }
}