using System.Net;
using MaintenanceManagement.Tests.Infrastructure;
using MaintenanceManagement.Web.Data;
using MaintenanceManagement.Web.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace MaintenanceManagement.Tests.Integration;

public class DashboardIntegrationTests
    : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;

    public DashboardIntegrationTests(
        CustomWebApplicationFactory factory)
    {
        _factory = factory;
    }

    private async Task<WorkOrder> CreateTestWorkOrderAsync(
        string? technicianId,
        WorkOrderStatus status = WorkOrderStatus.Open,
        WorkOrderPriority priority = WorkOrderPriority.Critical,
        MaintenanceType maintenanceType = MaintenanceType.Preventive,
        int dueInDays = 7)
    {
        await _factory.SeedTestUsersAsync();

        using var scope = _factory.Services.CreateScope();

        var context = scope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();

        var userManager = scope.ServiceProvider
            .GetRequiredService<UserManager<IdentityUser>>();

        var administrator = await userManager.FindByEmailAsync(
            TestUsers.AdministratorEmail);

        var identifier = Guid.NewGuid().ToString("N");

        var asset = new Asset
        {
            Name = $"Dashboard Equipment {identifier}",
            AssetNumber = $"TEST-{identifier}",
            Category = "Mechanical Equipment",
            Location = "Production Hall A",
            Status = AssetStatus.Operational
        };

        context.Assets.Add(asset);
        await context.SaveChangesAsync();

        var order = new WorkOrder
        {
            Title = $"Dashboard Task {identifier}",
            Description = "Dashboard integration test.",
            AssetId = asset.Id,
            MaintenanceType = maintenanceType,
            Priority = priority,
            Status = status,
            AssignedTechnicianId = technicianId,
            CreatedById = administrator!.Id,
            CreatedAt = DateTime.UtcNow,
            DueDate = DateTime.UtcNow.Date.AddDays(dueInDays),

            CompletedAt = status == WorkOrderStatus.Completed
                ? DateTime.UtcNow
                : null,

            CompletionNotes = status == WorkOrderStatus.Completed
                ? "Equipment inspected successfully."
                : null
        };

        context.WorkOrders.Add(order);
        await context.SaveChangesAsync();

        return order;
    }

    // Administrator dashboard

    [Fact]
    public async Task Administrator_Dashboard_ReturnsOk()
    {
        using var client =
            await _factory.CreateAuthenticatedClientAsync(
                TestUsers.AdministratorEmail);

        using var response = await client.GetAsync(
            "/Home/AdminDashboard");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Administrator_Dashboard_DisplaysRecentWorkOrders()
    {
        var order = await CreateTestWorkOrderAsync(
            TestUsers.TechnicianOneId);

        using var client =
            await _factory.CreateAuthenticatedClientAsync(
                TestUsers.AdministratorEmail);

        using var response = await client.GetAsync(
            "/Home/AdminDashboard");

        var content = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains(order.Title, content);
    }

    [Fact]
    public async Task Administrator_Dashboard_DisplaysOrdersFromBothTechnicians()
    {
        var firstOrder = await CreateTestWorkOrderAsync(
            TestUsers.TechnicianOneId);

        var secondOrder = await CreateTestWorkOrderAsync(
            TestUsers.TechnicianTwoId);

        using var client =
            await _factory.CreateAuthenticatedClientAsync(
                TestUsers.AdministratorEmail);

        using var response = await client.GetAsync(
            "/Home/AdminDashboard");

        var content = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains(firstOrder.Title, content);
        Assert.Contains(secondOrder.Title, content);
    }

    [Fact]
    public async Task Administrator_Dashboard_DisplaysUnassignedWorkOrder()
    {
        var order = await CreateTestWorkOrderAsync(null);

        using var client =
            await _factory.CreateAuthenticatedClientAsync(
                TestUsers.AdministratorEmail);

        using var response = await client.GetAsync(
            "/Home/AdminDashboard");

        var content = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains(order.Title, content);
    }

    // Technician dashboard

    [Theory]
    [InlineData(TestUsers.TechnicianOneEmail)]
    [InlineData(TestUsers.TechnicianTwoEmail)]
    public async Task Technician_Dashboard_ReturnsOk(string email)
    {
        using var client =
            await _factory.CreateAuthenticatedClientAsync(email);

        using var response = await client.GetAsync(
            "/Home/TechnicianDashboard");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    // Dashboard data isolation

    [Theory]
    [InlineData(
        TestUsers.TechnicianOneEmail,
        TestUsers.TechnicianOneId,
        TestUsers.TechnicianTwoId)]
    [InlineData(
        TestUsers.TechnicianTwoEmail,
        TestUsers.TechnicianTwoId,
        TestUsers.TechnicianOneId)]
    public async Task Technician_Dashboard_DisplaysOnlyOwnWorkOrders(
        string email,
        string ownTechnicianId,
        string otherTechnicianId)
    {
        var ownOrder = await CreateTestWorkOrderAsync(
            ownTechnicianId,
            dueInDays: -30);

        var otherOrder = await CreateTestWorkOrderAsync(
            otherTechnicianId,
            dueInDays: -30);

        var unassignedOrder = await CreateTestWorkOrderAsync(
            null,
            dueInDays: -30);

        using var client =
            await _factory.CreateAuthenticatedClientAsync(email);

        using var response = await client.GetAsync(
            "/Home/TechnicianDashboard");

        var content = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains(ownOrder.Title, content);
        Assert.DoesNotContain(otherOrder.Title, content);
        Assert.DoesNotContain(unassignedOrder.Title, content);
    }

    [Fact]
    public async Task Technician_Dashboard_DisplaysUrgentWorkOrder()
    {
        var order = await CreateTestWorkOrderAsync(
            TestUsers.TechnicianOneId,
            priority: WorkOrderPriority.Critical,
            dueInDays: -60);

        using var client =
            await _factory.CreateAuthenticatedClientAsync(
                TestUsers.TechnicianOneEmail);

        using var response = await client.GetAsync(
            "/Home/TechnicianDashboard");

        var content = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains(order.Title, content);
    }

    [Fact]
    public async Task Technician_Dashboard_DisplaysRecentlyCompletedWork()
    {
        var order = await CreateTestWorkOrderAsync(
            TestUsers.TechnicianOneId,
            status: WorkOrderStatus.Completed);

        using var client =
            await _factory.CreateAuthenticatedClientAsync(
                TestUsers.TechnicianOneEmail);

        using var response = await client.GetAsync(
            "/Home/TechnicianDashboard");

        var content = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains(order.Title, content);
    }

    [Fact]
    public async Task Technician_Dashboard_DoesNotDisplayOtherTechniciansCompletedWork()
    {
        var ownOrder = await CreateTestWorkOrderAsync(
            TestUsers.TechnicianOneId,
            status: WorkOrderStatus.Completed);

        var otherOrder = await CreateTestWorkOrderAsync(
            TestUsers.TechnicianTwoId,
            status: WorkOrderStatus.Completed);

        using var client =
            await _factory.CreateAuthenticatedClientAsync(
                TestUsers.TechnicianOneEmail);

        using var response = await client.GetAsync(
            "/Home/TechnicianDashboard");

        var content = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains(ownOrder.Title, content);
        Assert.DoesNotContain(otherOrder.Title, content);
    }

    [Fact]
    public async Task Technician_Dashboard_DoesNotDisplayCancelledWorkOrder()
    {
        var order = await CreateTestWorkOrderAsync(
            TestUsers.TechnicianOneId,
            status: WorkOrderStatus.Cancelled);

        using var client =
            await _factory.CreateAuthenticatedClientAsync(
                TestUsers.TechnicianOneEmail);

        using var response = await client.GetAsync(
            "/Home/TechnicianDashboard");

        var content = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.DoesNotContain(order.Title, content);
    }
}