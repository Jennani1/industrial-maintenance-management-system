using System.Net;
using MaintenanceManagement.Tests.Infrastructure;
using MaintenanceManagement.Web.Data;
using MaintenanceManagement.Web.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace MaintenanceManagement.Tests.Integration;

public class MaintenanceHistoryIntegrationTests
    : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;

    public MaintenanceHistoryIntegrationTests(
        CustomWebApplicationFactory factory)
    {
        _factory = factory;
    }

    private async Task<WorkOrder> CreateTestRecordAsync(
        string? technicianId = TestUsers.TechnicianOneId,
        MaintenanceType maintenanceType = MaintenanceType.Preventive,
        WorkOrderStatus status = WorkOrderStatus.Completed,
        int completedDaysAgo = 0)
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
            Name = $"History Equipment {identifier}",
            AssetNumber = $"TEST-{identifier}",
            Category = "Mechanical Equipment",
            Location = "Production Hall A",
            Status = AssetStatus.Operational
        };

        context.Assets.Add(asset);
        await context.SaveChangesAsync();

        var order = new WorkOrder
        {
            Title = $"Maintenance History {identifier}",
            Description = "Maintenance history integration test.",
            AssetId = asset.Id,
            MaintenanceType = maintenanceType,
            Priority = WorkOrderPriority.Medium,
            Status = status,
            AssignedTechnicianId = technicianId,
            CreatedById = administrator!.Id,
            CreatedAt = DateTime.UtcNow.AddDays(
                -completedDaysAgo - 7),

            CompletedAt = status == WorkOrderStatus.Completed
                ? DateTime.UtcNow.Date.AddDays(-completedDaysAgo)
                : null,

            CompletionNotes = status == WorkOrderStatus.Completed
                ? $"Maintenance completed successfully {identifier}"
                : null
        };

        context.WorkOrders.Add(order);
        await context.SaveChangesAsync();

        return order;
    }

    // Administrator visibility

    [Fact]
    public async Task Administrator_History_DisplaysCompletedRecords()
    {
        var record = await CreateTestRecordAsync();

        using var client =
            await _factory.CreateAuthenticatedClientAsync(
                TestUsers.AdministratorEmail);

        using var response = await client.GetAsync(
            "/MaintenanceHistory");

        var content = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains(record.Title, content);
        Assert.Contains(record.CompletionNotes!, content);
    }

    [Fact]
    public async Task Administrator_History_DisplaysBothTechniciansRecords()
    {
        var firstRecord = await CreateTestRecordAsync(
            TestUsers.TechnicianOneId);

        var secondRecord = await CreateTestRecordAsync(
            TestUsers.TechnicianTwoId);

        using var client =
            await _factory.CreateAuthenticatedClientAsync(
                TestUsers.AdministratorEmail);

        using var response = await client.GetAsync(
            "/MaintenanceHistory");

        var content = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains(firstRecord.Title, content);
        Assert.Contains(secondRecord.Title, content);
    }

    // Completed records only

    [Theory]
    [InlineData(WorkOrderStatus.Open)]
    [InlineData(WorkOrderStatus.InProgress)]
    [InlineData(WorkOrderStatus.Cancelled)]
    public async Task History_ExcludesNonCompletedWorkOrders(
        WorkOrderStatus status)
    {
        var completedRecord = await CreateTestRecordAsync();

        var excludedRecord = await CreateTestRecordAsync(
            status: status);

        using var client =
            await _factory.CreateAuthenticatedClientAsync(
                TestUsers.AdministratorEmail);

        using var response = await client.GetAsync(
            "/MaintenanceHistory");

        var content = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains(completedRecord.Title, content);
        Assert.DoesNotContain(excludedRecord.Title, content);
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
    public async Task Technician_History_DisplaysOnlyOwnRecords(
        string email,
        string ownTechnicianId,
        string otherTechnicianId)
    {
        var ownRecord = await CreateTestRecordAsync(
            ownTechnicianId);

        var otherRecord = await CreateTestRecordAsync(
            otherTechnicianId);

        var unassignedRecord = await CreateTestRecordAsync(
            technicianId: null);

        using var client =
            await _factory.CreateAuthenticatedClientAsync(email);

        using var response = await client.GetAsync(
            "/MaintenanceHistory");

        var content = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains(ownRecord.Title, content);
        Assert.DoesNotContain(otherRecord.Title, content);
        Assert.DoesNotContain(unassignedRecord.Title, content);
    }

    // Search

    [Fact]
    public async Task History_SearchByTitle_ReturnsMatchingRecord()
    {
        var matchingRecord = await CreateTestRecordAsync();
        var otherRecord = await CreateTestRecordAsync();

        using var client =
            await _factory.CreateAuthenticatedClientAsync(
                TestUsers.AdministratorEmail);

        var searchTerm = Uri.EscapeDataString(
            matchingRecord.Title);

        using var response = await client.GetAsync(
            $"/MaintenanceHistory?searchString={searchTerm}");

        var content = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains(matchingRecord.Title, content);
        Assert.DoesNotContain(otherRecord.Title, content);
    }

    [Fact]
    public async Task History_SearchByCompletionNotes_ReturnsMatchingRecord()
    {
        var matchingRecord = await CreateTestRecordAsync();
        var otherRecord = await CreateTestRecordAsync();

        using var client =
            await _factory.CreateAuthenticatedClientAsync(
                TestUsers.AdministratorEmail);

        var searchTerm = Uri.EscapeDataString(
            matchingRecord.CompletionNotes!);

        using var response = await client.GetAsync(
            $"/MaintenanceHistory?searchString={searchTerm}");

        var content = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains(matchingRecord.Title, content);
        Assert.DoesNotContain(otherRecord.Title, content);
    }

    // Equipment filtering

    [Fact]
    public async Task History_AssetFilter_ReturnsMatchingRecords()
    {
        var matchingRecord = await CreateTestRecordAsync();
        var otherRecord = await CreateTestRecordAsync();

        using var client =
            await _factory.CreateAuthenticatedClientAsync(
                TestUsers.AdministratorEmail);

        using var response = await client.GetAsync(
            $"/MaintenanceHistory?assetId={matchingRecord.AssetId}");

        var content = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains(matchingRecord.Title, content);
        Assert.DoesNotContain(otherRecord.Title, content);
    }

    // Maintenance type filtering

    [Theory]
    [InlineData(MaintenanceType.Preventive)]
    [InlineData(MaintenanceType.Corrective)]
    public async Task History_MaintenanceTypeFilter_ReturnsMatchingRecords(
        MaintenanceType maintenanceType)
    {
        var matchingRecord = await CreateTestRecordAsync(
            maintenanceType: maintenanceType);

        var otherType =
            maintenanceType == MaintenanceType.Preventive
                ? MaintenanceType.Corrective
                : MaintenanceType.Preventive;

        var otherRecord = await CreateTestRecordAsync(
            maintenanceType: otherType);

        using var client =
            await _factory.CreateAuthenticatedClientAsync(
                TestUsers.AdministratorEmail);

        using var response = await client.GetAsync(
            $"/MaintenanceHistory?maintenanceType={(int)maintenanceType}");

        var content = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains(matchingRecord.Title, content);
        Assert.DoesNotContain(otherRecord.Title, content);
    }

    // Technician filtering

    [Fact]
    public async Task Administrator_TechnicianFilter_ReturnsMatchingRecords()
    {
        var matchingRecord = await CreateTestRecordAsync(
            TestUsers.TechnicianOneId);

        var otherRecord = await CreateTestRecordAsync(
            TestUsers.TechnicianTwoId);

        using var client =
            await _factory.CreateAuthenticatedClientAsync(
                TestUsers.AdministratorEmail);

        using var response = await client.GetAsync(
            $"/MaintenanceHistory?technicianId={TestUsers.TechnicianOneId}");

        var content = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains(matchingRecord.Title, content);
        Assert.DoesNotContain(otherRecord.Title, content);
    }

    // Date filtering

    [Fact]
    public async Task History_DateRange_ReturnsRecordsWithinRange()
    {
        var recentRecord = await CreateTestRecordAsync(
            completedDaysAgo: 3);

        var olderRecord = await CreateTestRecordAsync(
            completedDaysAgo: 60);

        var startDate = DateTime.UtcNow.Date
            .AddDays(-7).ToString("yyyy-MM-dd");

        var endDate = DateTime.UtcNow.Date
            .ToString("yyyy-MM-dd");

        using var client =
            await _factory.CreateAuthenticatedClientAsync(
                TestUsers.AdministratorEmail);

        using var response = await client.GetAsync(
            $"/MaintenanceHistory?startDate={startDate}&endDate={endDate}");

        var content = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains(recentRecord.Title, content);
        Assert.DoesNotContain(olderRecord.Title, content);
    }

    [Fact]
    public async Task History_EndDate_IncludesSelectedDay()
    {
        var record = await CreateTestRecordAsync(
            completedDaysAgo: 3);

        var endDate = record.CompletedAt!.Value
            .ToString("yyyy-MM-dd");

        using var client =
            await _factory.CreateAuthenticatedClientAsync(
                TestUsers.AdministratorEmail);

        using var response = await client.GetAsync(
            $"/MaintenanceHistory?endDate={endDate}");

        var content = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains(record.Title, content);
    }

    // Invalid filters

    [Theory]
    [InlineData("/MaintenanceHistory?maintenanceType=99")]
    [InlineData("/MaintenanceHistory?assetId=-1")]
    [InlineData("/MaintenanceHistory?technicianId=invalid-user")]
    [InlineData("/MaintenanceHistory?startDate=2027-02-01&endDate=2027-01-01")]
    [InlineData("/MaintenanceHistory?startDate=invalid-date")]
    public async Task History_InvalidFilter_ReturnsBadRequest(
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

    // Unauthorized filtering

    [Fact]
    public async Task Technician_FilterOtherTechnician_AccessDenied()
    {
        using var client =
            await _factory.CreateAuthenticatedClientAsync(
                TestUsers.TechnicianOneEmail);

        using var response = await client.GetAsync(
            $"/MaintenanceHistory?technicianId={TestUsers.TechnicianTwoId}");

        Assert.Equal(
            HttpStatusCode.Redirect,
            response.StatusCode);

        Assert.NotNull(response.Headers.Location);

        Assert.Contains(
            "/Identity/Account/AccessDenied",
            response.Headers.Location!.OriginalString);
    }
}