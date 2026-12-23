using System.Net;
using System.Text.RegularExpressions;
using MaintenanceManagement.Tests.Infrastructure;
using MaintenanceManagement.Web.Data;
using MaintenanceManagement.Web.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace MaintenanceManagement.Tests.Integration;

public class WorkOrderStatusIntegrationTests
    : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;

    public WorkOrderStatusIntegrationTests(
        CustomWebApplicationFactory factory)
    {
        _factory = factory;
    }

    private async Task<WorkOrder> CreateWorkOrderAsync(
        WorkOrderStatus status,
        string technicianId = TestUsers.TechnicianOneId)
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
            Name = $"Industrial Pump {identifier}",
            AssetNumber = $"TEST-{identifier}",
            Category = "Mechanical Equipment",
            Location = "Production Hall A",
            Status = AssetStatus.Operational
        };

        context.Assets.Add(asset);
        await context.SaveChangesAsync();

        var order = new WorkOrder
        {
            Title = $"Status Test {identifier}",
            Description = "Work order status integration test.",
            AssetId = asset.Id,
            MaintenanceType = MaintenanceType.Corrective,
            Priority = WorkOrderPriority.High,
            Status = status,
            AssignedTechnicianId = technicianId,
            CreatedById = administrator!.Id,
            CreatedAt = DateTime.UtcNow,
            DueDate = DateTime.UtcNow.Date.AddDays(7),

            CompletedAt = status == WorkOrderStatus.Completed
                ? DateTime.UtcNow
                : null,

            CompletionNotes = status == WorkOrderStatus.Completed
                ? "Previously completed."
                : null
        };

        context.WorkOrders.Add(order);
        await context.SaveChangesAsync();

        return order;
    }

    private async Task<WorkOrder> GetWorkOrderAsync(int id)
    {
        using var scope = _factory.Services.CreateScope();

        var context = scope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();

        return await context.WorkOrders.FindAsync(id)
            ?? throw new InvalidOperationException(
                "Test work order was not found.");
    }

    private static async Task<string> GetAntiforgeryTokenAsync(
        HttpClient client,
        int workOrderId)
    {
        using var response = await client.GetAsync(
            $"/WorkOrders/Details/{workOrderId}");

        response.EnsureSuccessStatusCode();

        var html = await response.Content.ReadAsStringAsync();

        var match = Regex.Match(
            html,
            @"<input\b(?=[^>]*\bname=""__RequestVerificationToken"")(?=[^>]*\bvalue=""([^""]+)"")[^>]*>",
            RegexOptions.IgnoreCase);

        Assert.True(
            match.Success,
            "Antiforgery token was not found.");

        return WebUtility.HtmlDecode(match.Groups[1].Value);
    }

    private static async Task<HttpResponseMessage> UpdateStatusAsync(
        HttpClient client,
        int workOrderId,
        WorkOrderStatus newStatus,
        string token,
        string completionNotes = "")
    {
        using var form = new FormUrlEncodedContent(
            new Dictionary<string, string>
            {
                ["newStatus"] = ((int)newStatus).ToString(),
                ["completionNotes"] = completionNotes,
                ["__RequestVerificationToken"] = token
            });

        return await client.PostAsync(
            $"/WorkOrders/UpdateStatus/{workOrderId}",
            form);
    }

    [Fact]
    public async Task Technician_StartOwnWorkOrder_UpdatesDatabase()
    {
        var order = await CreateWorkOrderAsync(
            WorkOrderStatus.Open);

        using var client =
            await _factory.CreateAuthenticatedClientAsync(
                TestUsers.TechnicianOneEmail);

        var token = await GetAntiforgeryTokenAsync(
            client, order.Id);

        using var response = await UpdateStatusAsync(
            client,
            order.Id,
            WorkOrderStatus.InProgress,
            token);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);

        var updatedOrder = await GetWorkOrderAsync(order.Id);

        Assert.Equal(
            WorkOrderStatus.InProgress,
            updatedOrder.Status);

        Assert.Null(updatedOrder.CompletedAt);
    }

    [Fact]
    public async Task Technician_CompleteOwnWorkOrder_SavesCompletionData()
    {
        var order = await CreateWorkOrderAsync(
            WorkOrderStatus.InProgress);

        using var client =
            await _factory.CreateAuthenticatedClientAsync(
                TestUsers.TechnicianOneEmail);

        var token = await GetAntiforgeryTokenAsync(
            client, order.Id);

        const string notes =
            "Equipment inspected and operating pressure restored.";

        using var response = await UpdateStatusAsync(
            client,
            order.Id,
            WorkOrderStatus.Completed,
            token,
            notes);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);

        var updatedOrder = await GetWorkOrderAsync(order.Id);

        Assert.Equal(
            WorkOrderStatus.Completed,
            updatedOrder.Status);

        Assert.NotNull(updatedOrder.CompletedAt);
        Assert.Equal(notes, updatedOrder.CompletionNotes);
    }

    [Fact]
    public async Task Technician_CompleteWithoutNotes_StatusRemainsUnchanged()
    {
        var order = await CreateWorkOrderAsync(
            WorkOrderStatus.InProgress);

        using var client =
            await _factory.CreateAuthenticatedClientAsync(
                TestUsers.TechnicianOneEmail);

        var token = await GetAntiforgeryTokenAsync(
            client, order.Id);

        using var response = await UpdateStatusAsync(
            client,
            order.Id,
            WorkOrderStatus.Completed,
            token);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);

        var updatedOrder = await GetWorkOrderAsync(order.Id);

        Assert.Equal(
            WorkOrderStatus.InProgress,
            updatedOrder.Status);

        Assert.Null(updatedOrder.CompletedAt);
    }

    [Fact]
    public async Task Technician_SkipRequiredStatus_StatusRemainsOpen()
    {
        var order = await CreateWorkOrderAsync(
            WorkOrderStatus.Open);

        using var client =
            await _factory.CreateAuthenticatedClientAsync(
                TestUsers.TechnicianOneEmail);

        var token = await GetAntiforgeryTokenAsync(
            client, order.Id);

        using var response = await UpdateStatusAsync(
            client,
            order.Id,
            WorkOrderStatus.Completed,
            token,
            "Maintenance completed.");

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);

        var updatedOrder = await GetWorkOrderAsync(order.Id);

        Assert.Equal(
            WorkOrderStatus.Open,
            updatedOrder.Status);
    }

    [Fact]
    public async Task Technician_CancelOwnWorkOrder_StatusRemainsUnchanged()
    {
        var order = await CreateWorkOrderAsync(
            WorkOrderStatus.Open);

        using var client =
            await _factory.CreateAuthenticatedClientAsync(
                TestUsers.TechnicianOneEmail);

        var token = await GetAntiforgeryTokenAsync(
            client, order.Id);

        using var response = await UpdateStatusAsync(
            client,
            order.Id,
            WorkOrderStatus.Cancelled,
            token);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);

        var updatedOrder = await GetWorkOrderAsync(order.Id);

        Assert.Equal(
            WorkOrderStatus.Open,
            updatedOrder.Status);
    }

    [Theory]
    [InlineData(WorkOrderStatus.Open)]
    [InlineData(WorkOrderStatus.InProgress)]
    public async Task Administrator_CancelActiveWorkOrder_UpdatesDatabase(
        WorkOrderStatus initialStatus)
    {
        var order = await CreateWorkOrderAsync(initialStatus);

        using var client =
            await _factory.CreateAuthenticatedClientAsync(
                TestUsers.AdministratorEmail);

        var token = await GetAntiforgeryTokenAsync(
            client, order.Id);

        using var response = await UpdateStatusAsync(
            client,
            order.Id,
            WorkOrderStatus.Cancelled,
            token);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);

        var updatedOrder = await GetWorkOrderAsync(order.Id);

        Assert.Equal(
            WorkOrderStatus.Cancelled,
            updatedOrder.Status);
    }

    [Fact]
    public async Task Technician_UpdateOtherTechniciansOrder_ReturnsNotFound()
    {
        var ownOrder = await CreateWorkOrderAsync(
            WorkOrderStatus.Open);

        var otherOrder = await CreateWorkOrderAsync(
            WorkOrderStatus.Open,
            TestUsers.TechnicianTwoId);

        using var client =
            await _factory.CreateAuthenticatedClientAsync(
                TestUsers.TechnicianOneEmail);

        var token = await GetAntiforgeryTokenAsync(
            client, ownOrder.Id);

        using var response = await UpdateStatusAsync(
            client,
            otherOrder.Id,
            WorkOrderStatus.InProgress,
            token);

        Assert.Equal(
            HttpStatusCode.NotFound,
            response.StatusCode);

        var updatedOrder = await GetWorkOrderAsync(otherOrder.Id);

        Assert.Equal(
            WorkOrderStatus.Open,
            updatedOrder.Status);
    }

    [Fact]
    public async Task Administrator_ReopenCompletedOrder_StatusRemainsCompleted()
    {
        var completedOrder = await CreateWorkOrderAsync(
            WorkOrderStatus.Completed);

        var activeOrder = await CreateWorkOrderAsync(
            WorkOrderStatus.Open);

        using var client =
            await _factory.CreateAuthenticatedClientAsync(
                TestUsers.AdministratorEmail);

        var token = await GetAntiforgeryTokenAsync(
            client, activeOrder.Id);

        using var response = await UpdateStatusAsync(
            client,
            completedOrder.Id,
            WorkOrderStatus.Open,
            token);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);

        var updatedOrder = await GetWorkOrderAsync(
            completedOrder.Id);

        Assert.Equal(
            WorkOrderStatus.Completed,
            updatedOrder.Status);

        Assert.NotNull(updatedOrder.CompletedAt);
        Assert.Equal(
            "Previously completed.",
            updatedOrder.CompletionNotes);
    }

    [Fact]
    public async Task StatusUpdate_WithoutAntiforgeryToken_ReturnsBadRequest()
    {
        var order = await CreateWorkOrderAsync(
            WorkOrderStatus.Open);

        using var client =
            await _factory.CreateAuthenticatedClientAsync(
                TestUsers.TechnicianOneEmail);

        using var form = new FormUrlEncodedContent(
            new Dictionary<string, string>
            {
                ["newStatus"] =
                    ((int)WorkOrderStatus.InProgress).ToString()
            });

        using var response = await client.PostAsync(
            $"/WorkOrders/UpdateStatus/{order.Id}",
            form);

        Assert.Equal(
            HttpStatusCode.BadRequest,
            response.StatusCode);

        var updatedOrder = await GetWorkOrderAsync(order.Id);

        Assert.Equal(
            WorkOrderStatus.Open,
            updatedOrder.Status);
    }
}