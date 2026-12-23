using MaintenanceManagement.Web.ViewModels;
using Xunit;

namespace MaintenanceManagement.Tests.ViewModels;

public class AdminDashboardViewModelTests
{
    // Active work order calculations

    [Theory]
    [InlineData(0, 0, 0)]
    [InlineData(5, 0, 5)]
    [InlineData(0, 5, 5)]
    [InlineData(5, 3, 8)]
    [InlineData(100, 50, 150)]
    public void ActiveWorkOrders_ReturnsCorrectTotal(
        int openWorkOrders,
        int inProgressWorkOrders,
        int expected)
    {
        // Arrange
        var model = new AdminDashboardViewModel
        {
            OpenWorkOrders = openWorkOrders,
            InProgressWorkOrders = inProgressWorkOrders
        };

        // Act
        var result = model.ActiveWorkOrders;

        // Assert
        Assert.Equal(expected, result);
    }

    [Fact]
    public void ActiveWorkOrders_ExcludesCompletedAndCancelled()
    {
        // Arrange
        var model = new AdminDashboardViewModel
        {
            TotalWorkOrders = 20,
            OpenWorkOrders = 5,
            InProgressWorkOrders = 3,
            CompletedWorkOrders = 10,
            CancelledWorkOrders = 2
        };

        // Act
        var result = model.ActiveWorkOrders;

        // Assert
        Assert.Equal(8, result);
    }

    // Completion rate calculations

    [Theory]
    [InlineData(0, 0, 0, 0.0)]
    [InlineData(10, 0, 0, 0.0)]
    [InlineData(10, 5, 0, 50.0)]
    [InlineData(10, 10, 0, 100.0)]
    [InlineData(10, 4, 2, 50.0)]
    [InlineData(10, 8, 2, 100.0)]
    [InlineData(10, 0, 10, 0.0)]
    [InlineData(100, 75, 0, 75.0)]
    [InlineData(3, 1, 0, 33.3)]
    [InlineData(3, 2, 0, 66.7)]
    public void CompletionRate_ReturnsExpectedPercentage(
        int totalWorkOrders,
        int completedWorkOrders,
        int cancelledWorkOrders,
        double expected)
    {
        // Arrange
        var model = new AdminDashboardViewModel
        {
            TotalWorkOrders = totalWorkOrders,
            CompletedWorkOrders = completedWorkOrders,
            CancelledWorkOrders = cancelledWorkOrders
        };

        // Act
        var result = model.CompletionRate;

        // Assert
        Assert.Equal(expected, result, 1);
    }

    [Fact]
    public void CompletionRate_ExcludesCancelledWorkOrders()
    {
        // Arrange
        var model = new AdminDashboardViewModel
        {
            TotalWorkOrders = 20,
            CompletedWorkOrders = 12,
            CancelledWorkOrders = 5
        };

        // Act
        var result = model.CompletionRate;

        // Assert
        Assert.Equal(80.0, result, 1);
    }

    [Fact]
    public void CompletionRate_AllWorkOrdersCancelled_ReturnsZero()
    {
        // Arrange
        var model = new AdminDashboardViewModel
        {
            TotalWorkOrders = 10,
            CompletedWorkOrders = 0,
            CancelledWorkOrders = 10
        };

        // Act
        var result = model.CompletionRate;

        // Assert
        Assert.Equal(0.0, result);
    }

    [Fact]
    public void CompletionRate_NegativeRelevantWorkOrderCount_ReturnsZero()
    {
        // Arrange
        var model = new AdminDashboardViewModel
        {
            TotalWorkOrders = 5,
            CancelledWorkOrders = 10,
            CompletedWorkOrders = 0
        };

        // Act
        var result = model.CompletionRate;

        // Assert
        Assert.Equal(0.0, result);
    }

    // Default values

    [Fact]
    public void NewViewModel_StatisticsAreInitializedToZero()
    {
        // Arrange
        var model = new AdminDashboardViewModel();

        // Assert
        Assert.Equal(0, model.TotalAssets);
        Assert.Equal(0, model.OperationalAssets);
        Assert.Equal(0, model.AssetsUnderMaintenance);
        Assert.Equal(0, model.OutOfServiceAssets);
        Assert.Equal(0, model.DecommissionedAssets);

        Assert.Equal(0, model.TotalWorkOrders);
        Assert.Equal(0, model.OpenWorkOrders);
        Assert.Equal(0, model.InProgressWorkOrders);
        Assert.Equal(0, model.CompletedWorkOrders);
        Assert.Equal(0, model.CancelledWorkOrders);
        Assert.Equal(0, model.OverdueWorkOrders);
        Assert.Equal(0, model.UnassignedWorkOrders);

        Assert.Equal(0, model.LowPriorityWorkOrders);
        Assert.Equal(0, model.MediumPriorityWorkOrders);
        Assert.Equal(0, model.HighPriorityWorkOrders);
        Assert.Equal(0, model.CriticalPriorityWorkOrders);

        Assert.Equal(0, model.ActiveWorkOrders);
        Assert.Equal(0.0, model.CompletionRate);
    }

    [Fact]
    public void NewViewModel_RecentWorkOrders_IsEmpty()
    {
        // Arrange
        var model = new AdminDashboardViewModel();

        // Assert
        Assert.NotNull(model.RecentWorkOrders);
        Assert.Empty(model.RecentWorkOrders);
    }

    [Fact]
    public void NewViewModel_UpcomingMaintenance_IsEmpty()
    {
        // Arrange
        var model = new AdminDashboardViewModel();

        // Assert
        Assert.NotNull(model.UpcomingMaintenance);
        Assert.Empty(model.UpcomingMaintenance);
    }

    [Fact]
    public void NewViewModel_LastUpdatedAt_UsesUtc()
    {
        // Arrange
        var before = DateTime.UtcNow;

        // Act
        var model = new AdminDashboardViewModel();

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