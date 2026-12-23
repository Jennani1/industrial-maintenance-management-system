using MaintenanceManagement.Web.Models;
using MaintenanceManagement.Web.ViewModels;
using Xunit;

namespace MaintenanceManagement.Tests.ViewModels;

public class MaintenanceHistoryViewModelTests
{
    // Preventive maintenance rate calculations

    [Theory]
    [InlineData(0, 0, 0.0)]
    [InlineData(10, 0, 0.0)]
    [InlineData(10, 5, 50.0)]
    [InlineData(10, 10, 100.0)]
    [InlineData(100, 75, 75.0)]
    [InlineData(3, 1, 33.3)]
    [InlineData(3, 2, 66.7)]
    [InlineData(6, 1, 16.7)]
    [InlineData(8, 1, 12.5)]
    [InlineData(200, 150, 75.0)]
    public void PreventiveMaintenanceRate_ReturnsExpectedPercentage(
        int totalCompletedWorkOrders,
        int preventiveMaintenanceCount,
        double expected)
    {
        // Arrange
        var model = new MaintenanceHistoryViewModel
        {
            TotalCompletedWorkOrders = totalCompletedWorkOrders,
            PreventiveMaintenanceCount = preventiveMaintenanceCount
        };

        // Act
        var result = model.PreventiveMaintenanceRate;

        // Assert
        Assert.Equal(expected, result, 1);
    }

    [Fact]
    public void PreventiveMaintenanceRate_NoCompletedWorkOrders_ReturnsZero()
    {
        // Arrange
        var model = new MaintenanceHistoryViewModel
        {
            TotalCompletedWorkOrders = 0,
            PreventiveMaintenanceCount = 0
        };

        // Act
        var result = model.PreventiveMaintenanceRate;

        // Assert
        Assert.Equal(0.0, result);
    }

    [Fact]
    public void PreventiveMaintenanceRate_UsesTotalCompletedRecords()
    {
        // Arrange
        var model = new MaintenanceHistoryViewModel
        {
            TotalCompletedWorkOrders = 20,
            PreventiveMaintenanceCount = 15,
            CorrectiveMaintenanceCount = 5,
            FilteredRecordCount = 3
        };

        // Act
        var result = model.PreventiveMaintenanceRate;

        // Assert
        Assert.Equal(75.0, result, 1);
    }

    // Filter detection

    [Fact]
    public void HasActiveFilters_NoFilters_ReturnsFalse()
    {
        // Arrange
        var model = new MaintenanceHistoryViewModel();

        // Act
        var result = model.HasActiveFilters;

        // Assert
        Assert.False(result);
    }

    [Fact]
    public void HasActiveFilters_SearchString_ReturnsTrue()
    {
        // Arrange
        var model = new MaintenanceHistoryViewModel
        {
            SearchString = "Hydraulic Pump"
        };

        // Act
        var result = model.HasActiveFilters;

        // Assert
        Assert.True(result);
    }

    [Fact]
    public void HasActiveFilters_EquipmentFilter_ReturnsTrue()
    {
        // Arrange
        var model = new MaintenanceHistoryViewModel
        {
            AssetId = 1
        };

        // Act
        var result = model.HasActiveFilters;

        // Assert
        Assert.True(result);
    }

    [Theory]
    [InlineData(MaintenanceType.Preventive)]
    [InlineData(MaintenanceType.Corrective)]
    public void HasActiveFilters_MaintenanceType_ReturnsTrue(
        MaintenanceType maintenanceType)
    {
        // Arrange
        var model = new MaintenanceHistoryViewModel
        {
            MaintenanceType = maintenanceType
        };

        // Act
        var result = model.HasActiveFilters;

        // Assert
        Assert.True(result);
    }

    [Fact]
    public void HasActiveFilters_TechnicianFilter_ReturnsTrue()
    {
        // Arrange
        var model = new MaintenanceHistoryViewModel
        {
            TechnicianId = "technician-001"
        };

        // Act
        var result = model.HasActiveFilters;

        // Assert
        Assert.True(result);
    }

    [Fact]
    public void HasActiveFilters_StartDate_ReturnsTrue()
    {
        // Arrange
        var model = new MaintenanceHistoryViewModel
        {
            StartDate = new DateTime(2026, 12, 1)
        };

        // Act
        var result = model.HasActiveFilters;

        // Assert
        Assert.True(result);
    }

    [Fact]
    public void HasActiveFilters_EndDate_ReturnsTrue()
    {
        // Arrange
        var model = new MaintenanceHistoryViewModel
        {
            EndDate = new DateTime(2026, 12, 31)
        };

        // Act
        var result = model.HasActiveFilters;

        // Assert
        Assert.True(result);
    }

    [Fact]
    public void HasActiveFilters_CombinedFilters_ReturnsTrue()
    {
        // Arrange
        var model = new MaintenanceHistoryViewModel
        {
            SearchString = "Hydraulic",
            AssetId = 1,
            MaintenanceType = MaintenanceType.Preventive,
            TechnicianId = "technician-001",
            StartDate = new DateTime(2026, 12, 1),
            EndDate = new DateTime(2026, 12, 31)
        };

        // Act
        var result = model.HasActiveFilters;

        // Assert
        Assert.True(result);
    }

    [Fact]
    public void HasActiveFilters_ClearedFilters_ReturnsFalse()
    {
        // Arrange
        var model = new MaintenanceHistoryViewModel
        {
            SearchString = "Hydraulic",
            AssetId = 1,
            MaintenanceType = MaintenanceType.Preventive
        };

        Assert.True(model.HasActiveFilters);

        // Act
        model.SearchString = null;
        model.AssetId = null;
        model.MaintenanceType = null;

        // Assert
        Assert.False(model.HasActiveFilters);
    }

    // Default values

    [Fact]
    public void NewViewModel_StatisticsAreInitializedToZero()
    {
        // Arrange
        var model = new MaintenanceHistoryViewModel();

        // Assert
        Assert.Equal(0, model.TotalCompletedWorkOrders);
        Assert.Equal(0, model.PreventiveMaintenanceCount);
        Assert.Equal(0, model.CorrectiveMaintenanceCount);
        Assert.Equal(0, model.MaintainedAssetsCount);
        Assert.Equal(0, model.FilteredRecordCount);
        Assert.Equal(0.0, model.PreventiveMaintenanceRate);
    }

    [Fact]
    public void NewViewModel_MaintenanceRecords_IsEmpty()
    {
        // Arrange
        var model = new MaintenanceHistoryViewModel();

        // Assert
        Assert.NotNull(model.MaintenanceRecords);
        Assert.Empty(model.MaintenanceRecords);
    }

    [Fact]
    public void NewViewModel_Assets_IsEmpty()
    {
        // Arrange
        var model = new MaintenanceHistoryViewModel();

        // Assert
        Assert.NotNull(model.Assets);
        Assert.Empty(model.Assets);
    }

    [Fact]
    public void NewViewModel_Technicians_IsEmpty()
    {
        // Arrange
        var model = new MaintenanceHistoryViewModel();

        // Assert
        Assert.NotNull(model.Technicians);
        Assert.Empty(model.Technicians);
    }

    [Fact]
    public void NewViewModel_FiltersAreInitializedToNull()
    {
        // Arrange
        var model = new MaintenanceHistoryViewModel();

        // Assert
        Assert.Null(model.SearchString);
        Assert.Null(model.AssetId);
        Assert.Null(model.MaintenanceType);
        Assert.Null(model.TechnicianId);
        Assert.Null(model.StartDate);
        Assert.Null(model.EndDate);
    }

    [Fact]
    public void NewViewModel_LastUpdatedAt_UsesUtc()
    {
        // Arrange
        var before = DateTime.UtcNow;

        // Act
        var model = new MaintenanceHistoryViewModel();

        var after = DateTime.UtcNow;

        // Assert
        Assert.Equal(
            DateTimeKind.Utc,
            model.LastUpdatedAt.Kind);

        Assert.InRange(
            model.LastUpdatedAt,
            before,
            after);
    }
}