using System.Net;
using MaintenanceManagement.Tests.Infrastructure;
using MaintenanceManagement.Web.Data;
using MaintenanceManagement.Web.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace MaintenanceManagement.Tests.Integration;

public class WorkOrderManagementTests
    : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;

    public WorkOrderManagementTests(
        CustomWebApplicationFactory factory)
    {
        _factory = factory;
    }

    private async Task<WorkOrder> CreateTestWorkOrderAsync(
        string? technicianId = null,
        MaintenanceType maintenanceType = MaintenanceType.Corrective,
        WorkOrderPriority priority = WorkOrderPriority.Medium,
        WorkOrderStatus status = WorkOrderStatus.Open)
    {
        await _factory.SeedTestUsersAsync();

        using var scope = _factory.Services.CreateScope();

        var context = scope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();

        var userManager = scope.ServiceProvider
            .GetRequiredService<UserManager<IdentityUser>>();

        var administrator = await userManager.FindByEmailAsync(
            TestUsers.AdministratorEmail);

        if (administrator == null)
        {
            throw new InvalidOperationException(
                "Test administrator was not found.");
        }

        var identifier = Guid.NewGuid().ToString("N");

        var asset = new Asset
        {
            Name = $"Industrial Pump {identifier}",
            AssetNumber = $"TEST-{identifier}",
            Category = "Mechanical Equipment",
            Location = "Production Hall A",
            Status = AssetStatus.Operational,
            CreatedAt = DateTime.UtcNow
        };

        context.Assets.Add(asset);

        await context.SaveChangesAsync();

        var workOrder = new WorkOrder
        {
            Title = $"Maintenance Task {identifier}",
            Description = "Industrial maintenance integration test.",
            AssetId = asset.Id,
            MaintenanceType = maintenanceType,
            Priority = priority,
            Status = status,
            AssignedTechnicianId = technicianId,
            CreatedById = administrator.Id,
            CreatedAt = DateTime.UtcNow,
            DueDate = DateTime.UtcNow.Date.AddDays(7),

            CompletedAt = status == WorkOrderStatus.Completed
                ? DateTime.UtcNow
                : null,

            CompletionNotes = status == WorkOrderStatus.Completed
                ? "Maintenance completed successfully."
                : null
        };

        context.WorkOrders.Add(workOrder);

        await context.SaveChangesAsync();

        return workOrder;
    }

    // Administrator access

    [Fact]
    public async Task Administrator_WorkOrderRegister_DisplaysAllOrders()
    {
        var firstOrder = await CreateTestWorkOrderAsync(
            TestUsers.TechnicianOneId);

        var secondOrder = await CreateTestWorkOrderAsync(
            TestUsers.TechnicianTwoId);

        var unassignedOrder = await CreateTestWorkOrderAsync();

        using var client =
            await _factory.CreateAuthenticatedClientAsync(
                TestUsers.AdministratorEmail);

        using var response = await client.GetAsync("/WorkOrders");

        var content = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains(firstOrder.Title, content);
        Assert.Contains(secondOrder.Title, content);
        Assert.Contains(unassignedOrder.Title, content);
    }

    // Technician data isolation

    [Theory]
    [InlineData(
        TestUsers.TechnicianOneEmail,
        TestUsers.TechnicianOneId,
        TestUsers.TechnicianTwoId)]
    [InlineData(
        TestUsers.TechnicianTwoEmail,
        TestUsers.TechnicianTwoId,
        TestUsers.TechnicianOneId)]
    public async Task Technician_WorkOrderRegister_DisplaysOnlyAssignedOrders(
        string email,
        string ownTechnicianId,
        string otherTechnicianId)
    {
        var ownOrder = await CreateTestWorkOrderAsync(
            ownTechnicianId);

        var otherOrder = await CreateTestWorkOrderAsync(
            otherTechnicianId);

        var unassignedOrder = await CreateTestWorkOrderAsync();

        using var client =
            await _factory.CreateAuthenticatedClientAsync(email);

        using var response = await client.GetAsync("/WorkOrders");

        var content = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains(ownOrder.Title, content);
        Assert.DoesNotContain(otherOrder.Title, content);
        Assert.DoesNotContain(unassignedOrder.Title, content);
    }

    // Work order details

    [Fact]
    public async Task Administrator_WorkOrderDetails_ReturnsOk()
    {
        var order = await CreateTestWorkOrderAsync(
            TestUsers.TechnicianOneId);

        using var client =
            await _factory.CreateAuthenticatedClientAsync(
                TestUsers.AdministratorEmail);

        using var response = await client.GetAsync(
            $"/WorkOrders/Details/{order.Id}");

        var content = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains(order.Title, content);
    }

    [Fact]
    public async Task Technician_OwnWorkOrderDetails_ReturnsOk()
    {
        var order = await CreateTestWorkOrderAsync(
            TestUsers.TechnicianOneId);

        using var client =
            await _factory.CreateAuthenticatedClientAsync(
                TestUsers.TechnicianOneEmail);

        using var response = await client.GetAsync(
            $"/WorkOrders/Details/{order.Id}");

        var content = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains(order.Title, content);
    }

    [Fact]
    public async Task Technician_OtherTechniciansWorkOrder_ReturnsNotFound()
    {
        var order = await CreateTestWorkOrderAsync(
            TestUsers.TechnicianTwoId);

        using var client =
            await _factory.CreateAuthenticatedClientAsync(
                TestUsers.TechnicianOneEmail);

        using var response = await client.GetAsync(
            $"/WorkOrders/Details/{order.Id}");

        Assert.Equal(
            HttpStatusCode.NotFound,
            response.StatusCode);
    }

    [Fact]
    public async Task Technician_UnassignedWorkOrder_ReturnsNotFound()
    {
        var order = await CreateTestWorkOrderAsync();

        using var client =
            await _factory.CreateAuthenticatedClientAsync(
                TestUsers.TechnicianOneEmail);

        using var response = await client.GetAsync(
            $"/WorkOrders/Details/{order.Id}");

        Assert.Equal(
            HttpStatusCode.NotFound,
            response.StatusCode);
    }

    [Fact]
    public async Task WorkOrderDetails_NonExistingOrder_ReturnsNotFound()
    {
        using var client =
            await _factory.CreateAuthenticatedClientAsync(
                TestUsers.AdministratorEmail);

        using var response = await client.GetAsync(
            "/WorkOrders/Details/2147483647");

        Assert.Equal(
            HttpStatusCode.NotFound,
            response.StatusCode);
    }

    // Maintenance type filtering

    [Theory]
    [InlineData(MaintenanceType.Preventive)]
    [InlineData(MaintenanceType.Corrective)]
    public async Task WorkOrderFilter_MaintenanceType_ReturnsMatchingOrders(
        MaintenanceType maintenanceType)
    {
        var matchingOrder = await CreateTestWorkOrderAsync(
            maintenanceType: maintenanceType);

        var otherType =
            maintenanceType == MaintenanceType.Preventive
                ? MaintenanceType.Corrective
                : MaintenanceType.Preventive;

        var otherOrder = await CreateTestWorkOrderAsync(
            maintenanceType: otherType);

        using var client =
            await _factory.CreateAuthenticatedClientAsync(
                TestUsers.AdministratorEmail);

        using var response = await client.GetAsync(
            $"/WorkOrders?maintenanceType={(int)maintenanceType}");

        var content = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains(matchingOrder.Title, content);
        Assert.DoesNotContain(otherOrder.Title, content);
    }

    // Priority filtering

    [Theory]
    [InlineData(WorkOrderPriority.Low)]
    [InlineData(WorkOrderPriority.Medium)]
    [InlineData(WorkOrderPriority.High)]
    [InlineData(WorkOrderPriority.Critical)]
    public async Task WorkOrderFilter_Priority_ReturnsMatchingOrders(
        WorkOrderPriority priority)
    {
        var matchingOrder = await CreateTestWorkOrderAsync(
            priority: priority);

        var otherPriority =
            priority == WorkOrderPriority.Low
                ? WorkOrderPriority.High
                : WorkOrderPriority.Low;

        var otherOrder = await CreateTestWorkOrderAsync(
            priority: otherPriority);

        using var client =
            await _factory.CreateAuthenticatedClientAsync(
                TestUsers.AdministratorEmail);

        using var response = await client.GetAsync(
            $"/WorkOrders?priority={(int)priority}");

        var content = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains(matchingOrder.Title, content);
        Assert.DoesNotContain(otherOrder.Title, content);
    }

    // Status filtering

    [Theory]
    [InlineData(WorkOrderStatus.Open)]
    [InlineData(WorkOrderStatus.InProgress)]
    [InlineData(WorkOrderStatus.Completed)]
    [InlineData(WorkOrderStatus.Cancelled)]
    public async Task WorkOrderFilter_Status_ReturnsMatchingOrders(
        WorkOrderStatus status)
    {
        var matchingOrder = await CreateTestWorkOrderAsync(
            status: status);

        var otherStatus =
            status == WorkOrderStatus.Open
                ? WorkOrderStatus.InProgress
                : WorkOrderStatus.Open;

        var otherOrder = await CreateTestWorkOrderAsync(
            status: otherStatus);

        using var client =
            await _factory.CreateAuthenticatedClientAsync(
                TestUsers.AdministratorEmail);

        using var response = await client.GetAsync(
            $"/WorkOrders?status={(int)status}");

        var content = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains(matchingOrder.Title, content);
        Assert.DoesNotContain(otherOrder.Title, content);
    }

    // Technician assignment filtering

    [Fact]
    public async Task Administrator_TechnicianFilter_ReturnsAssignedOrders()
    {
        var matchingOrder = await CreateTestWorkOrderAsync(
            TestUsers.TechnicianOneId);

        var otherOrder = await CreateTestWorkOrderAsync(
            TestUsers.TechnicianTwoId);

        using var client =
            await _factory.CreateAuthenticatedClientAsync(
                TestUsers.AdministratorEmail);

        using var response = await client.GetAsync(
            $"/WorkOrders?technicianId={TestUsers.TechnicianOneId}");

        var content = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains(matchingOrder.Title, content);
        Assert.DoesNotContain(otherOrder.Title, content);
    }

    [Fact]
    public async Task Administrator_UnassignedFilter_ReturnsUnassignedOrders()
    {
        var unassignedOrder = await CreateTestWorkOrderAsync();

        var assignedOrder = await CreateTestWorkOrderAsync(
            TestUsers.TechnicianOneId);

        using var client =
            await _factory.CreateAuthenticatedClientAsync(
                TestUsers.AdministratorEmail);

        using var response = await client.GetAsync(
            "/WorkOrders?technicianId=unassigned");

        var content = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains(unassignedOrder.Title, content);
        Assert.DoesNotContain(assignedOrder.Title, content);
    }

    // Invalid filters

    [Theory]
    [InlineData("/WorkOrders?maintenanceType=99")]
    [InlineData("/WorkOrders?priority=99")]
    [InlineData("/WorkOrders?status=99")]
    [InlineData("/WorkOrders?technicianId=invalid-user")]
    public async Task WorkOrderFilter_InvalidValue_ReturnsBadRequest(
        string url)
    {
        using var client =
            await _factory.CreateAuthenticatedClientAsync(
                TestUsers.AdministratorEmail);

        using var response = await client.GetAsync(url);

        Assert.Equal(
            HttpStatusCode.BadRequest,
            response.StatusCode);
    }

    // Editing permissions

    [Fact]
    public async Task Administrator_EditActiveWorkOrder_ReturnsOk()
    {
        var order = await CreateTestWorkOrderAsync(
            status: WorkOrderStatus.Open);

        using var client =
            await _factory.CreateAuthenticatedClientAsync(
                TestUsers.AdministratorEmail);

        using var response = await client.GetAsync(
            $"/WorkOrders/Edit/{order.Id}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Theory]
    [InlineData(WorkOrderStatus.Completed)]
    [InlineData(WorkOrderStatus.Cancelled)]
    public async Task Administrator_EditTerminalWorkOrder_ReturnsBadRequest(
        WorkOrderStatus status)
    {
        var order = await CreateTestWorkOrderAsync(
            status: status);

        using var client =
            await _factory.CreateAuthenticatedClientAsync(
                TestUsers.AdministratorEmail);

        using var response = await client.GetAsync(
            $"/WorkOrders/Edit/{order.Id}");

        Assert.Equal(
            HttpStatusCode.BadRequest,
            response.StatusCode);
    }

    [Fact]
    public async Task Technician_EditOwnWorkOrder_AccessDenied()
    {
        var order = await CreateTestWorkOrderAsync(
            TestUsers.TechnicianOneId);

        using var client =
            await _factory.CreateAuthenticatedClientAsync(
                TestUsers.TechnicianOneEmail);

        using var response = await client.GetAsync(
            $"/WorkOrders/Edit/{order.Id}");

        Assert.Equal(
            HttpStatusCode.Redirect,
            response.StatusCode);

        Assert.NotNull(response.Headers.Location);

        Assert.Contains(
            "/Identity/Account/AccessDenied",
            response.Headers.Location!.OriginalString);
    }
}