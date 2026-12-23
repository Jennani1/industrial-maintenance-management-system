using System.Net;
using MaintenanceManagement.Tests.Infrastructure;
using Xunit;

namespace MaintenanceManagement.Tests.Integration;

public class AuthorizationTests
    : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;

    public AuthorizationTests(
        CustomWebApplicationFactory factory)
    {
        _factory = factory;
    }

    // Administrator access

    [Theory]
    [InlineData("/Home/AdminDashboard")]
    [InlineData("/Assets")]
    [InlineData("/Assets/Create")]
    [InlineData("/WorkOrders")]
    [InlineData("/WorkOrders/Create")]
    [InlineData("/MaintenanceHistory")]
    public async Task Administrator_AuthorizedPage_ReturnsOk(
        string url)
    {
        // Arrange
        using var client =
            await _factory.CreateAuthenticatedClientAsync(
                TestUsers.AdministratorEmail);

        // Act
        using var response = await client.GetAsync(url);

        // Assert
        Assert.Equal(
            HttpStatusCode.OK,
            response.StatusCode);
    }

    // Technician access

    [Theory]
    [InlineData("/Home/TechnicianDashboard")]
    [InlineData("/Assets")]
    [InlineData("/WorkOrders")]
    [InlineData("/MaintenanceHistory")]
    public async Task Technician_AuthorizedPage_ReturnsOk(
        string url)
    {
        // Arrange
        using var client =
            await _factory.CreateAuthenticatedClientAsync(
                TestUsers.TechnicianOneEmail);

        // Act
        using var response = await client.GetAsync(url);

        // Assert
        Assert.Equal(
            HttpStatusCode.OK,
            response.StatusCode);
    }

    // Technician restricted access

    [Theory]
    [InlineData("/Home/AdminDashboard")]
    [InlineData("/Assets/Create")]
    [InlineData("/Assets/Edit/1")]
    [InlineData("/Assets/Delete/1")]
    [InlineData("/WorkOrders/Create")]
    [InlineData("/WorkOrders/Edit/1")]
    [InlineData("/Admin")]
    public async Task Technician_RestrictedPage_RedirectsToAccessDenied(
        string url)
    {
        // Arrange
        using var client =
            await _factory.CreateAuthenticatedClientAsync(
                TestUsers.TechnicianOneEmail);

        // Act
        using var response = await client.GetAsync(url);

        // Assert
        Assert.Equal(
            HttpStatusCode.Redirect,
            response.StatusCode);

        Assert.NotNull(response.Headers.Location);

        Assert.Contains(
            "/Identity/Account/AccessDenied",
            response.Headers.Location!.OriginalString);
    }

    // Administrator restricted access

    [Fact]
    public async Task Administrator_TechnicianDashboard_RedirectsToAccessDenied()
    {
        // Arrange
        using var client =
            await _factory.CreateAuthenticatedClientAsync(
                TestUsers.AdministratorEmail);

        // Act
        using var response = await client.GetAsync(
            "/Home/TechnicianDashboard");

        // Assert
        Assert.Equal(
            HttpStatusCode.Redirect,
            response.StatusCode);

        Assert.NotNull(response.Headers.Location);

        Assert.Contains(
            "/Identity/Account/AccessDenied",
            response.Headers.Location!.OriginalString);
    }

    // Role-based dashboard redirection

    [Fact]
    public async Task Administrator_Home_RedirectsToAdminDashboard()
    {
        // Arrange
        using var client =
            await _factory.CreateAuthenticatedClientAsync(
                TestUsers.AdministratorEmail);

        // Act
        using var response = await client.GetAsync("/");

        // Assert
        Assert.Equal(
            HttpStatusCode.Redirect,
            response.StatusCode);

        Assert.NotNull(response.Headers.Location);

        Assert.Contains(
            "/Home/AdminDashboard",
            response.Headers.Location!.OriginalString);
    }

    [Fact]
    public async Task Technician_Home_RedirectsToTechnicianDashboard()
    {
        // Arrange
        using var client =
            await _factory.CreateAuthenticatedClientAsync(
                TestUsers.TechnicianOneEmail);

        // Act
        using var response = await client.GetAsync("/");

        // Assert
        Assert.Equal(
            HttpStatusCode.Redirect,
            response.StatusCode);

        Assert.NotNull(response.Headers.Location);

        Assert.Contains(
            "/Home/TechnicianDashboard",
            response.Headers.Location!.OriginalString);
    }

    // Technician filter restrictions

    [Theory]
    [InlineData("/WorkOrders?technicianId=test-technician-002")]
    [InlineData("/MaintenanceHistory?technicianId=test-technician-002")]
    public async Task Technician_RestrictedFilter_RedirectsToAccessDenied(
        string url)
    {
        // Arrange
        using var client =
            await _factory.CreateAuthenticatedClientAsync(
                TestUsers.TechnicianOneEmail);

        // Act
        using var response = await client.GetAsync(url);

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