using MaintenanceManagement.Tests.Infrastructure;
using MaintenanceManagement.Web.Data;
using MaintenanceManagement.Web.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace MaintenanceManagement.Tests.Integration;

public class WorkOrderConcurrencyTests
    : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;

    public WorkOrderConcurrencyTests(
        CustomWebApplicationFactory factory)
    {
        _factory = factory;
    }

    private async Task<WorkOrder> CreateWorkOrderAsync(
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

        var identifier = Guid.NewGuid().ToString("N");

        var asset = new Asset
        {
            Name = $"Concurrency Test Pump {identifier}",
            AssetNumber = $"TEST-{identifier}",
            Category = "Mechanical Equipment",
            Location = "Production Hall A",
            Status = AssetStatus.Operational
        };

        context.Assets.Add(asset);
        await context.SaveChangesAsync();

        var workOrder = new WorkOrder
        {
            Title = $"Concurrency Test {identifier}",
            Description = "Work order concurrency integration test.",
            AssetId = asset.Id,
            MaintenanceType = MaintenanceType.Corrective,
            Priority = WorkOrderPriority.High,
            Status = status,
            AssignedTechnicianId = TestUsers.TechnicianOneId,
            CreatedById = administrator!.Id,
            CreatedAt = DateTime.UtcNow,
            DueDate = DateTime.UtcNow.Date.AddDays(7)
        };

        context.WorkOrders.Add(workOrder);
        await context.SaveChangesAsync();

        return workOrder;
    }

    private async Task<WorkOrder> GetWorkOrderAsync(int id)
    {
        using var scope = _factory.Services.CreateScope();

        var context = scope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();

        return await context.WorkOrders
            .AsNoTracking()
            .SingleAsync(w => w.Id == id);
    }

    [Fact]
    public async Task ConcurrentStatusChange_RejectsStaleUpdate()
    {
        var order = await CreateWorkOrderAsync();

        using var firstScope = _factory.Services.CreateScope();
        using var secondScope = _factory.Services.CreateScope();

        var firstContext = firstScope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();

        var secondContext = secondScope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();

        var firstOrder = await firstContext.WorkOrders
            .SingleAsync(w => w.Id == order.Id);

        var secondOrder = await secondContext.WorkOrders
            .SingleAsync(w => w.Id == order.Id);

        firstOrder.Status = WorkOrderStatus.InProgress;

        await firstContext.SaveChangesAsync();

        secondOrder.Title = "Stale administrator update";

        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(
            () => secondContext.SaveChangesAsync());

        var savedOrder = await GetWorkOrderAsync(order.Id);

        Assert.Equal(
            WorkOrderStatus.InProgress,
            savedOrder.Status);

        Assert.Equal(order.Title, savedOrder.Title);
    }

    [Fact]
    public async Task ConcurrentTechnicianReassignment_RejectsStaleUpdate()
    {
        var order = await CreateWorkOrderAsync();

        using var firstScope = _factory.Services.CreateScope();
        using var secondScope = _factory.Services.CreateScope();

        var firstContext = firstScope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();

        var secondContext = secondScope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();

        var firstOrder = await firstContext.WorkOrders
            .SingleAsync(w => w.Id == order.Id);

        var secondOrder = await secondContext.WorkOrders
            .SingleAsync(w => w.Id == order.Id);

        firstOrder.AssignedTechnicianId =
            TestUsers.TechnicianTwoId;

        await firstContext.SaveChangesAsync();

        secondOrder.Description = "Stale description update.";

        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(
            () => secondContext.SaveChangesAsync());

        var savedOrder = await GetWorkOrderAsync(order.Id);

        Assert.Equal(
            TestUsers.TechnicianTwoId,
            savedOrder.AssignedTechnicianId);

        Assert.Equal(
            order.Description,
            savedOrder.Description);
    }

    [Fact]
    public async Task ConcurrentCompletion_PreventsStaleWorkOrderEdit()
    {
        var order = await CreateWorkOrderAsync(
            WorkOrderStatus.InProgress);

        using var firstScope = _factory.Services.CreateScope();
        using var secondScope = _factory.Services.CreateScope();

        var firstContext = firstScope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();

        var secondContext = secondScope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();

        var firstOrder = await firstContext.WorkOrders
            .SingleAsync(w => w.Id == order.Id);

        var secondOrder = await secondContext.WorkOrders
            .SingleAsync(w => w.Id == order.Id);

        const string completionNotes =
            "Maintenance completed successfully.";

        firstOrder.Status = WorkOrderStatus.Completed;
        firstOrder.CompletedAt = DateTime.UtcNow;
        firstOrder.CompletionNotes = completionNotes;

        await firstContext.SaveChangesAsync();

        secondOrder.Title = "Invalid edit after completion";
        secondOrder.Priority = WorkOrderPriority.Critical;

        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(
            () => secondContext.SaveChangesAsync());

        var savedOrder = await GetWorkOrderAsync(order.Id);

        Assert.Equal(
            WorkOrderStatus.Completed,
            savedOrder.Status);

        Assert.NotNull(savedOrder.CompletedAt);

        Assert.Equal(
            completionNotes,
            savedOrder.CompletionNotes);

        Assert.Equal(order.Title, savedOrder.Title);
        Assert.Equal(order.Priority, savedOrder.Priority);
    }

    [Fact]
    public async Task ConcurrentCancellation_PreventsStaleWorkOrderEdit()
    {
        var order = await CreateWorkOrderAsync();

        using var firstScope = _factory.Services.CreateScope();
        using var secondScope = _factory.Services.CreateScope();

        var firstContext = firstScope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();

        var secondContext = secondScope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();

        var firstOrder = await firstContext.WorkOrders
            .SingleAsync(w => w.Id == order.Id);

        var secondOrder = await secondContext.WorkOrders
            .SingleAsync(w => w.Id == order.Id);

        firstOrder.Status = WorkOrderStatus.Cancelled;

        await firstContext.SaveChangesAsync();

        secondOrder.Title = "Invalid edit after cancellation";

        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(
            () => secondContext.SaveChangesAsync());

        var savedOrder = await GetWorkOrderAsync(order.Id);

        Assert.Equal(
            WorkOrderStatus.Cancelled,
            savedOrder.Status);

        Assert.Equal(order.Title, savedOrder.Title);
    }

    [Fact]
    public async Task UpdateWithoutConflict_SavesSuccessfully()
    {
        var order = await CreateWorkOrderAsync();

        using var scope = _factory.Services.CreateScope();

        var context = scope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();

        var workOrder = await context.WorkOrders
            .SingleAsync(w => w.Id == order.Id);

        const string updatedTitle =
            "Successfully updated maintenance task";

        workOrder.Title = updatedTitle;
        workOrder.Priority = WorkOrderPriority.Critical;

        await context.SaveChangesAsync();

        var savedOrder = await GetWorkOrderAsync(order.Id);

        Assert.Equal(updatedTitle, savedOrder.Title);

        Assert.Equal(
            WorkOrderPriority.Critical,
            savedOrder.Priority);

        Assert.Equal(
            WorkOrderStatus.Open,
            savedOrder.Status);
    }

    [Fact]
    public async Task ConcurrencyConflict_PreservesPreviouslySavedData()
    {
        var order = await CreateWorkOrderAsync();

        using var firstScope = _factory.Services.CreateScope();
        using var secondScope = _factory.Services.CreateScope();

        var firstContext = firstScope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();

        var secondContext = secondScope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();

        var firstOrder = await firstContext.WorkOrders
            .SingleAsync(w => w.Id == order.Id);

        var secondOrder = await secondContext.WorkOrders
            .SingleAsync(w => w.Id == order.Id);

        firstOrder.Status = WorkOrderStatus.InProgress;
        firstOrder.Priority = WorkOrderPriority.Critical;
        firstOrder.Description = "Successfully saved information.";

        await firstContext.SaveChangesAsync();

        secondOrder.Status = WorkOrderStatus.Cancelled;
        secondOrder.Priority = WorkOrderPriority.Low;
        secondOrder.Description = "Outdated information.";

        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(
            () => secondContext.SaveChangesAsync());

        var savedOrder = await GetWorkOrderAsync(order.Id);

        Assert.Equal(
            WorkOrderStatus.InProgress,
            savedOrder.Status);

        Assert.Equal(
            WorkOrderPriority.Critical,
            savedOrder.Priority);

        Assert.Equal(
            "Successfully saved information.",
            savedOrder.Description);

        Assert.Equal(order.Title, savedOrder.Title);

        Assert.Equal(
            TestUsers.TechnicianOneId,
            savedOrder.AssignedTechnicianId);
    }
}