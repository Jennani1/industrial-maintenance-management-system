using MaintenanceManagement.Web.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace MaintenanceManagement.Tests.Infrastructure;

public class CustomWebApplicationFactory
    : WebApplicationFactory<Program>
{
    private readonly string _databasePath = Path.Combine(
        Path.GetTempPath(),
        $"imms-test-{Guid.NewGuid():N}.db");

    private readonly SemaphoreSlim _seedLock = new(1, 1);

    protected override void ConfigureWebHost(
        IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.ConfigureAppConfiguration((context, configuration) =>
        {
            var testSettings = new Dictionary<string, string?>
            {
                ["ConnectionStrings:DefaultConnection"] =
                    $"Data Source={_databasePath};Pooling=False",

                ["Admin:Email"] =
                    TestUsers.AdministratorEmail,

                ["Admin:Password"] =
                    "ImmsTestAdmin123!"
            };

            configuration.AddInMemoryCollection(testSettings);
        });

        builder.ConfigureTestServices(services =>
        {
            services.AddAuthentication(options =>
            {
                options.DefaultAuthenticateScheme =
                    TestAuthenticationHandler.SchemeName;
            })
            .AddScheme<
                AuthenticationSchemeOptions,
                TestAuthenticationHandler>(
                    TestAuthenticationHandler.SchemeName,
                    options => { });
        });
    }

    public async Task SeedTestUsersAsync()
    {
        await _seedLock.WaitAsync();

        try
        {
            using var scope = Services.CreateScope();

            var userManager = scope.ServiceProvider
                .GetRequiredService<UserManager<IdentityUser>>();

            await EnsureTechnicianAsync(
                userManager,
                TestUsers.TechnicianOneId,
                TestUsers.TechnicianOneEmail);

            await EnsureTechnicianAsync(
                userManager,
                TestUsers.TechnicianTwoId,
                TestUsers.TechnicianTwoEmail);
        }
        finally
        {
            _seedLock.Release();
        }
    }

    private static async Task EnsureTechnicianAsync(
        UserManager<IdentityUser> userManager,
        string userId,
        string email)
    {
        var user = await userManager.FindByIdAsync(userId);

        if (user == null)
        {
            user = new IdentityUser
            {
                Id = userId,
                UserName = email,
                Email = email,
                EmailConfirmed = true
            };

            var createResult = await userManager.CreateAsync(
                user,
                "ImmsTestTechnician123!");

            if (!createResult.Succeeded)
            {
                throw new InvalidOperationException(
                    string.Join("; ",
                        createResult.Errors.Select(
                            error => error.Description)));
            }
        }

        if (!await userManager.IsInRoleAsync(
                user,
                AppRoles.Technician))
        {
            var roleResult = await userManager.AddToRoleAsync(
                user,
                AppRoles.Technician);

            if (!roleResult.Succeeded)
            {
                throw new InvalidOperationException(
                    string.Join("; ",
                        roleResult.Errors.Select(
                            error => error.Description)));
            }
        }
    }

    public async Task<HttpClient> CreateAuthenticatedClientAsync(
        string email)
    {
        await SeedTestUsersAsync();

        using var scope = Services.CreateScope();

        var userManager = scope.ServiceProvider
            .GetRequiredService<UserManager<IdentityUser>>();

        var user = await userManager.FindByEmailAsync(email);

        if (user == null)
        {
            throw new InvalidOperationException(
                $"Test user '{email}' was not found.");
        }

        var roles = await userManager.GetRolesAsync(user);

        if (roles.Count != 1)
        {
            throw new InvalidOperationException(
                "The test user must have exactly one role.");
        }

        var client = CreateClient(
            new WebApplicationFactoryClientOptions
            {
                AllowAutoRedirect = false,
                BaseAddress = new Uri("https://localhost")
            });

        client.DefaultRequestHeaders.Add(
            "X-Test-UserId",
            user.Id);

        client.DefaultRequestHeaders.Add(
            "X-Test-Email",
            user.Email!);

        client.DefaultRequestHeaders.Add(
            "X-Test-Role",
            roles[0]);

        return client;
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);

        if (disposing)
        {
            DeleteDatabaseFiles();
        }
    }

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();

        DeleteDatabaseFiles();
    }

    private void DeleteDatabaseFiles()
    {
        var databaseFiles = new[]
        {
            _databasePath,
            _databasePath + "-shm",
            _databasePath + "-wal",
            _databasePath + "-journal"
        };

        foreach (var file in databaseFiles)
        {
            if (File.Exists(file))
            {
                File.Delete(file);
            }
        }
    }
}