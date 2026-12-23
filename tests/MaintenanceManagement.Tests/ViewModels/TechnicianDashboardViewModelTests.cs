using MaintenanceManagement.Web.ViewModels;
using Xunit;

namespace MaintenanceManagement.Tests.ViewModels;

public class TechnicianDashboardViewModelTests
{
    // Active work order calculations

    [Theory]
    [InlineData(0, 0, 0)]
    [InlineData(5, 0, 5)]
    [InlineData(0, 5, 5)]
    [InlineData(4, 3, 7)]
    [InlineData(50, 25, 75)]
    public void ActiveWorkOrders_ReturnsCorrectTotal(
        int openWorkOrders,
        int inProgressWorkOrders,
        int expected)
    {
        // Arrange
        var model = new TechnicianDashboardViewModel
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
        var model = new TechnicianDashboardViewModel
        {
            TotalAssignedWorkOrders = 20,
            OpenWorkOrders = 4,
            InProgressWorkOrders = 3,
            CompletedWorkOrders = 10,
            CancelledWorkOrders = 3
        };

        // Act
        var result = model.ActiveWorkOrders;

        // Assert
        Assert.Equal(7, result);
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
        int totalAssignedWorkOrders,
        int completedWorkOrders,
        int cancelledWorkOrders,
        double expected)
    {
        // Arrange
        var model = new TechnicianDashboardViewModel
        {
            TotalAssignedWorkOrders = totalAssignedWorkOrders,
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
        var model = new TechnicianDashboardViewModel
        {
            TotalAssignedWorkOrders = 20,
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
        var model = new TechnicianDashboardViewModel
        {
            TotalAssignedWorkOrders = 10,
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
        var model = new TechnicianDashboardViewModel
        {
            TotalAssignedWorkOrders = 5,
            CancelledWorkOrders = 10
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
        var model = new TechnicianDashboardViewModel();

        // Assert
        Assert.Equal(0, model.TotalAssignedWorkOrders);
        Assert.Equal(0, model.OpenWorkOrders);
        Assert.Equal(0, model.InProgressWorkOrders);
        Assert.Equal(0, model.CompletedWorkOrders);
        Assert.Equal(0, model.CancelledWorkOrders);

        Assert.Equal(0, model.OverdueWorkOrders);
        Assert.Equal(0, model.DueTodayWorkOrders);

        Assert.Equal(0, model.LowPriorityWorkOrders);
        Assert.Equal(0, model.MediumPriorityWorkOrders);
        Assert.Equal(0, model.HighPriorityWorkOrders);
        Assert.Equal(0, model.CriticalPriorityWorkOrders);

        Assert.Equal(0, model.ActiveWorkOrders);
        Assert.Equal(0.0, model.CompletionRate);
    }

    [Fact]
    public void NewViewModel_UrgentWorkOrders_IsEmpty()
    {
        // Arrange
        var model = new TechnicianDashboardViewModel();

        // Assert
        Assert.NotNull(model.UrgentWorkOrders);
        Assert.Empty(model.UrgentWorkOrders);
    }

    [Fact]
    public void NewViewModel_UpcomingTasks_IsEmpty()
    {
        // Arrange
        var model = new TechnicianDashboardViewModel();

        // Assert
        Assert.NotNull(model.UpcomingTasks);
        Assert.Empty(model.UpcomingTasks);
    }

    [Fact]
    public void NewViewModel_RecentCompletedWork_IsEmpty()
    {
        // Arrange
        var model = new TechnicianDashboardViewModel();

        // Assert
        Assert.NotNull(model.RecentCompletedWork);
        Assert.Empty(model.RecentCompletedWork);
    }

    [Fact]
    public void NewViewModel_LastUpdatedAt_UsesUtc()
    {
        // Arrange
        var before = DateTime.UtcNow;

        // Act
        var model = new TechnicianDashboardViewModel();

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
