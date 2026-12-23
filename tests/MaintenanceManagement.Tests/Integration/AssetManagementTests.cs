using System.Net;
using MaintenanceManagement.Tests.Infrastructure;
using MaintenanceManagement.Web.Data;
using MaintenanceManagement.Web.Models;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace MaintenanceManagement.Tests.Integration;

public class AssetManagementTests
    : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;

    public AssetManagementTests(
        CustomWebApplicationFactory factory)
    {
        _factory = factory;
    }

    // Test data

    private async Task<Asset> CreateTestAssetAsync(
        AssetStatus status = AssetStatus.Operational)
    {
        using var scope = _factory.Services.CreateScope();

        var context = scope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();

        var identifier = Guid.NewGuid().ToString("N");

        var asset = new Asset
        {
            Name = $"Hydraulic Pump {identifier}",
            AssetNumber = $"TEST-{identifier}",
            Category = "Mechanical Equipment",
            Location = "Production Hall A",
            Manufacturer = "Bosch Rexroth",
            Description = "Industrial integration test equipment.",
            Status = status,
            CreatedAt = DateTime.UtcNow
        };

        context.Assets.Add(asset);

        await context.SaveChangesAsync();

        return asset;
    }

    // Asset register

    [Fact]
    public async Task Administrator_AssetRegister_DisplaysStoredAsset()
    {
        // Arrange
        var asset = await CreateTestAssetAsync();

        using var client =
            await _factory.CreateAuthenticatedClientAsync(
                TestUsers.AdministratorEmail);

        // Act
        using var response = await client.GetAsync("/Assets");

        var content = await response.Content.ReadAsStringAsync();

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains(asset.Name, content);
        Assert.Contains(asset.AssetNumber, content);
    }

    [Fact]
    public async Task Technician_AssetRegister_DisplaysStoredAsset()
    {
        // Arrange
        var asset = await CreateTestAssetAsync();

        using var client =
            await _factory.CreateAuthenticatedClientAsync(
                TestUsers.TechnicianOneEmail);

        // Act
        using var response = await client.GetAsync("/Assets");

        var content = await response.Content.ReadAsStringAsync();

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains(asset.Name, content);
        Assert.Contains(asset.AssetNumber, content);
    }

    // Asset details

    [Theory]
    [InlineData(TestUsers.AdministratorEmail)]
    [InlineData(TestUsers.TechnicianOneEmail)]
    public async Task AssetDetails_ExistingAsset_ReturnsOk(
        string email)
    {
        // Arrange
        var asset = await CreateTestAssetAsync();

        using var client =
            await _factory.CreateAuthenticatedClientAsync(email);

        // Act
        using var response = await client.GetAsync(
            $"/Assets/Details/{asset.Id}");

        var content = await response.Content.ReadAsStringAsync();

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains(asset.Name, content);
        Assert.Contains(asset.AssetNumber, content);
        Assert.Contains(asset.Manufacturer!, content);
    }

    [Fact]
    public async Task AssetDetails_NonExistingAsset_ReturnsNotFound()
    {
        // Arrange
        using var client =
            await _factory.CreateAuthenticatedClientAsync(
                TestUsers.AdministratorEmail);

        // Act
        using var response = await client.GetAsync(
            "/Assets/Details/2147483647");

        // Assert
        Assert.Equal(
            HttpStatusCode.NotFound,
            response.StatusCode);
    }

    // Asset search

    [Fact]
    public async Task AssetSearch_AssetNumber_ReturnsMatchingAsset()
    {
        // Arrange
        var matchingAsset = await CreateTestAssetAsync();
        var otherAsset = await CreateTestAssetAsync();

        using var client =
            await _factory.CreateAuthenticatedClientAsync(
                TestUsers.AdministratorEmail);

        // Act
        using var response = await client.GetAsync(
            $"/Assets?searchString={matchingAsset.AssetNumber}");

        var content = await response.Content.ReadAsStringAsync();

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains(matchingAsset.Name, content);
        Assert.DoesNotContain(otherAsset.Name, content);
    }

    [Fact]
    public async Task AssetSearch_LowercaseAssetNumber_ReturnsMatchingAsset()
    {
        // Arrange
        var asset = await CreateTestAssetAsync();

        using var client =
            await _factory.CreateAuthenticatedClientAsync(
                TestUsers.AdministratorEmail);

        var searchTerm = asset.AssetNumber.ToLowerInvariant();

        // Act
        using var response = await client.GetAsync(
            $"/Assets?searchString={searchTerm}");

        var content = await response.Content.ReadAsStringAsync();

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains(asset.Name, content);
    }

    [Fact]
    public async Task AssetSearch_NoMatchingAsset_DisplaysEmptyState()
    {
        // Arrange
        using var client =
            await _factory.CreateAuthenticatedClientAsync(
                TestUsers.AdministratorEmail);

        var searchTerm = Guid.NewGuid().ToString("N");

        // Act
        using var response = await client.GetAsync(
            $"/Assets?searchString={searchTerm}");

        var content = await response.Content.ReadAsStringAsync();

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("No assets found", content);
    }

    // Asset status filtering

    [Theory]
    [InlineData(AssetStatus.Operational)]
    [InlineData(AssetStatus.UnderMaintenance)]
    [InlineData(AssetStatus.OutOfService)]
    [InlineData(AssetStatus.Decommissioned)]
    public async Task AssetFilter_Status_ReturnsMatchingAssets(
        AssetStatus status)
    {
        // Arrange
        var matchingAsset = await CreateTestAssetAsync(status);

        var otherStatus = status == AssetStatus.Operational
            ? AssetStatus.OutOfService
            : AssetStatus.Operational;

        var otherAsset = await CreateTestAssetAsync(otherStatus);

        using var client =
            await _factory.CreateAuthenticatedClientAsync(
                TestUsers.AdministratorEmail);

        // Act
        using var response = await client.GetAsync(
            $"/Assets?status={(int)status}");

        var content = await response.Content.ReadAsStringAsync();

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains(matchingAsset.Name, content);
        Assert.DoesNotContain(otherAsset.Name, content);
    }

    [Fact]
    public async Task AssetFilter_InvalidStatus_ReturnsBadRequest()
    {
        // Arrange
        using var client =
            await _factory.CreateAuthenticatedClientAsync(
                TestUsers.AdministratorEmail);

        // Act
        using var response = await client.GetAsync(
            "/Assets?status=99");

        // Assert
        Assert.Equal(
            HttpStatusCode.BadRequest,
            response.StatusCode);
    }

    // Combined search and status filtering

    [Fact]
    public async Task AssetFilter_CombinedFilters_ReturnsMatchingAsset()
    {
        // Arrange
        var asset = await CreateTestAssetAsync(
            AssetStatus.UnderMaintenance);

        var otherAsset = await CreateTestAssetAsync(
            AssetStatus.UnderMaintenance);

        using var client =
            await _factory.CreateAuthenticatedClientAsync(
                TestUsers.AdministratorEmail);

        // Act
        using var response = await client.GetAsync(
            $"/Assets?searchString={asset.AssetNumber}" +
            $"&status={(int)AssetStatus.UnderMaintenance}");

        var content = await response.Content.ReadAsStringAsync();

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains(asset.Name, content);
        Assert.DoesNotContain(otherAsset.Name, content);
    }

    // Administrator management permissions

    [Fact]
    public async Task Administrator_EditExistingAsset_ReturnsOk()
    {
        // Arrange
        var asset = await CreateTestAssetAsync();

        using var client =
            await _factory.CreateAuthenticatedClientAsync(
                TestUsers.AdministratorEmail);

        // Act
        using var response = await client.GetAsync(
            $"/Assets/Edit/{asset.Id}");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Administrator_DeleteExistingAsset_ReturnsOk()
    {
        // Arrange
        var asset = await CreateTestAssetAsync();

        using var client =
            await _factory.CreateAuthenticatedClientAsync(
                TestUsers.AdministratorEmail);

        // Act
        using var response = await client.GetAsync(
            $"/Assets/Delete/{asset.Id}");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    // Technician management restrictions

    [Theory]
    [InlineData("Edit")]
    [InlineData("Delete")]
    public async Task Technician_ManageExistingAsset_AccessDenied(
        string action)
    {
        // Arrange
        var asset = await CreateTestAssetAsync();

        using var client =
            await _factory.CreateAuthenticatedClientAsync(
                TestUsers.TechnicianOneEmail);

        // Act
        using var response = await client.GetAsync(
            $"/Assets/{action}/{asset.Id}");

        // Assert
        Assert.Equal(
            HttpStatusCode.Redirect,
            response.StatusCode);

        Assert.NotNull(response.Headers.Location);

        Assert.Contains(
            "/Identity/Account/AccessDenied",
            response.Headers.Location!.OriginalString);
    }
}