using System.Net;
using MaintenanceManagement.Tests.Infrastructure;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace MaintenanceManagement.Tests.Integration;

public class AuthenticationTests
    : IClassFixture<CustomWebApplicationFactory>
{
    private readonly HttpClient _client;

    public AuthenticationTests(
        CustomWebApplicationFactory factory)
    {
        _client = factory.CreateClient(
            new WebApplicationFactoryClientOptions
            {
                AllowAutoRedirect = false,
                BaseAddress = new Uri("https://localhost")
            });
    }

    // Public pages

    [Theory]
    [InlineData("/Identity/Account/Login")]
    [InlineData("/Identity/Account/Register")]
    public async Task PublicPage_AnonymousUser_ReturnsOk(
        string url)
    {
        // Act
        var response = await _client.GetAsync(url);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    // Protected pages

    [Theory]
    [InlineData("/")]
    [InlineData("/Home/Index")]
    [InlineData("/Home/AdminDashboard")]
    [InlineData("/Home/TechnicianDashboard")]
    [InlineData("/Assets")]
    [InlineData("/Assets/Create")]
    [InlineData("/WorkOrders")]
    [InlineData("/WorkOrders/Create")]
    [InlineData("/MaintenanceHistory")]
    public async Task ProtectedPage_AnonymousUser_RedirectsToLogin(
        string url)
    {
        // Act
        var response = await _client.GetAsync(url);

        // Assert
        Assert.Equal(
            HttpStatusCode.Redirect,
            response.StatusCode);

        Assert.NotNull(response.Headers.Location);

        Assert.Contains(
            "/Identity/Account/Login",
            response.Headers.Location!.OriginalString);
    }

    // Login page content

    [Fact]
    public async Task LoginPage_ReturnsHtmlContent()
    {
        // Act
        var response = await _client.GetAsync(
            "/Identity/Account/Login");

        // Assert
        Assert.Equal(
            HttpStatusCode.OK,
            response.StatusCode);

        Assert.Equal(
            "text/html",
            response.Content.Headers.ContentType?.MediaType);
    }
}