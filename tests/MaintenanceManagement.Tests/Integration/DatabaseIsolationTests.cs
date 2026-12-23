using MaintenanceManagement.Tests.Infrastructure;
using MaintenanceManagement.Web.Data;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace MaintenanceManagement.Tests.Integration;

public class DatabaseIsolationTests
{
    [Fact]
    public void TestDatabase_UsesTemporaryDatabase()
    {
        using var factory = new CustomWebApplicationFactory();

        using var scope = factory.Services.CreateScope();

        var context = scope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();

        var databasePath = Path.GetFullPath(
            context.Database.GetDbConnection().DataSource);

        var temporaryDirectory = Path.TrimEndingDirectorySeparator(
            Path.GetFullPath(Path.GetTempPath()));

        var databaseDirectory = Path.TrimEndingDirectorySeparator(
            Path.GetDirectoryName(databasePath)!);

        Assert.Equal(temporaryDirectory, databaseDirectory);

        Assert.StartsWith(
            "imms-test-",
            Path.GetFileName(databasePath));

        Assert.EndsWith(".db", databasePath);

        Assert.NotEqual(
            "app.db",
            Path.GetFileName(databasePath));
    }

    [Fact]
    public void SeparateFactories_UseDifferentDatabases()
    {
        using var firstFactory =
            new CustomWebApplicationFactory();

        using var secondFactory =
            new CustomWebApplicationFactory();

        using var firstScope =
            firstFactory.Services.CreateScope();

        using var secondScope =
            secondFactory.Services.CreateScope();

        var firstContext = firstScope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();

        var secondContext = secondScope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();

        var firstDatabase = Path.GetFullPath(
            firstContext.Database.GetDbConnection().DataSource);

        var secondDatabase = Path.GetFullPath(
            secondContext.Database.GetDbConnection().DataSource);

        Assert.NotEqual(firstDatabase, secondDatabase);
    }

    [Fact]
    public async Task TestDatabase_HasNoPendingMigrations()
    {
        using var factory = new CustomWebApplicationFactory();

        using var scope = factory.Services.CreateScope();

        var context = scope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();

        var pendingMigrations =
            await context.Database.GetPendingMigrationsAsync();

        Assert.Empty(pendingMigrations);
    }

    [Fact]
    public void TestingEnvironment_RejectsInvalidDatabase()
    {
        var invalidDatabasePath = Path.Combine(
            Path.GetTempPath(),
            $"invalid-database-{Guid.NewGuid():N}.db");

        try
        {
            using var factory = new CustomWebApplicationFactory();

            using var invalidFactory = factory.WithWebHostBuilder(
                builder =>
                {
                    builder.ConfigureAppConfiguration(
                        (context, configuration) =>
                        {
                            configuration.AddInMemoryCollection(
                                new Dictionary<string, string?>
                                {
                                    ["ConnectionStrings:DefaultConnection"] =
                                        $"Data Source={invalidDatabasePath};Pooling=False"
                                });
                        });
                });

            var exception = Record.Exception(() =>
            {
                _ = invalidFactory.Services;
            });

            Assert.NotNull(exception);

            Assert.Contains(
                "Integration tests must use an isolated temporary database.",
                exception.ToString());

            Assert.False(File.Exists(invalidDatabasePath));
        }
        finally
        {
            foreach (var suffix in new[] { "", "-wal", "-shm", "-journal" })
            {
                var file = invalidDatabasePath + suffix;

                if (File.Exists(file))
                {
                    File.Delete(file);
                }
            }
        }
    }
}