using MaintenanceManagement.Web.Models;
using MaintenanceManagement.Web.Services;
using Xunit;

namespace MaintenanceManagement.Tests.Services;

public class WorkOrderStatusServiceTests
{
    // Terminal status tests

    [Theory]
    [InlineData(WorkOrderStatus.Completed, true)]
    [InlineData(WorkOrderStatus.Cancelled, true)]
    [InlineData(WorkOrderStatus.Open, false)]
    [InlineData(WorkOrderStatus.InProgress, false)]
    public void IsTerminal_ReturnsExpectedResult(
        WorkOrderStatus status,
        bool expected)
    {
        // Act
        var result = WorkOrderStatusService.IsTerminal(status);

        // Assert
        Assert.Equal(expected, result);
    }

    // Valid status transitions

    [Theory]
    [InlineData(WorkOrderStatus.Open,
        WorkOrderStatus.InProgress, true)]
    [InlineData(WorkOrderStatus.Open,
        WorkOrderStatus.InProgress, false)]
    [InlineData(WorkOrderStatus.InProgress,
        WorkOrderStatus.Completed, true)]
    [InlineData(WorkOrderStatus.InProgress,
        WorkOrderStatus.Completed, false)]
    [InlineData(WorkOrderStatus.Open,
        WorkOrderStatus.Cancelled, true)]
    [InlineData(WorkOrderStatus.InProgress,
        WorkOrderStatus.Cancelled, true)]
    public void CanTransition_ValidTransition_ReturnsTrue(
        WorkOrderStatus currentStatus,
        WorkOrderStatus newStatus,
        bool isAdministrator)
    {
        // Act
        var result = WorkOrderStatusService.CanTransition(
            currentStatus,
            newStatus,
            isAdministrator);

        // Assert
        Assert.True(result);
    }

    // Invalid status transitions

    [Theory]
    [InlineData(WorkOrderStatus.Open,
        WorkOrderStatus.Completed, true)]
    [InlineData(WorkOrderStatus.Open,
        WorkOrderStatus.Completed, false)]
    [InlineData(WorkOrderStatus.InProgress,
        WorkOrderStatus.Open, true)]
    [InlineData(WorkOrderStatus.InProgress,
        WorkOrderStatus.Open, false)]
    [InlineData(WorkOrderStatus.Open,
        WorkOrderStatus.Cancelled, false)]
    [InlineData(WorkOrderStatus.InProgress,
        WorkOrderStatus.Cancelled, false)]
    [InlineData(WorkOrderStatus.Open,
        WorkOrderStatus.Open, true)]
    [InlineData(WorkOrderStatus.InProgress,
        WorkOrderStatus.InProgress, false)]
    public void CanTransition_InvalidTransition_ReturnsFalse(
        WorkOrderStatus currentStatus,
        WorkOrderStatus newStatus,
        bool isAdministrator)
    {
        // Act
        var result = WorkOrderStatusService.CanTransition(
            currentStatus,
            newStatus,
            isAdministrator);

        // Assert
        Assert.False(result);
    }

    // Completed and cancelled work orders

    [Theory]
    [InlineData(WorkOrderStatus.Completed,
        WorkOrderStatus.Open)]
    [InlineData(WorkOrderStatus.Completed,
        WorkOrderStatus.InProgress)]
    [InlineData(WorkOrderStatus.Completed,
        WorkOrderStatus.Completed)]
    [InlineData(WorkOrderStatus.Completed,
        WorkOrderStatus.Cancelled)]
    [InlineData(WorkOrderStatus.Cancelled,
        WorkOrderStatus.Open)]
    [InlineData(WorkOrderStatus.Cancelled,
        WorkOrderStatus.InProgress)]
    [InlineData(WorkOrderStatus.Cancelled,
        WorkOrderStatus.Completed)]
    [InlineData(WorkOrderStatus.Cancelled,
        WorkOrderStatus.Cancelled)]
    public void CanTransition_TerminalStatus_ReturnsFalse(
        WorkOrderStatus currentStatus,
        WorkOrderStatus newStatus)
    {
        // Act
        var administratorResult =
            WorkOrderStatusService.CanTransition(
                currentStatus,
                newStatus,
                true);

        var technicianResult =
            WorkOrderStatusService.CanTransition(
                currentStatus,
                newStatus,
                false);

        // Assert
        Assert.False(administratorResult);
        Assert.False(technicianResult);
    }

    // Invalid enum values

    [Theory]
    [InlineData((WorkOrderStatus)99,
        WorkOrderStatus.Open)]
    [InlineData(WorkOrderStatus.Open,
        (WorkOrderStatus)99)]
    [InlineData((WorkOrderStatus)(-1),
        WorkOrderStatus.InProgress)]
    public void CanTransition_InvalidStatusValue_ReturnsFalse(
        WorkOrderStatus currentStatus,
        WorkOrderStatus newStatus)
    {
        // Act
        var result = WorkOrderStatusService.CanTransition(
            currentStatus,
            newStatus,
            true);

        // Assert
        Assert.False(result);
    }

    // Allowed transitions for administrators

    [Fact]
    public void GetAllowedTransitions_OpenAdministrator_ReturnsExpectedStatuses()
    {
        // Act
        var result = WorkOrderStatusService.GetAllowedTransitions(
            WorkOrderStatus.Open,
            true);

        // Assert
        Assert.Equal(2, result.Count);
        Assert.Contains(WorkOrderStatus.InProgress, result);
        Assert.Contains(WorkOrderStatus.Cancelled, result);
    }

    [Fact]
    public void GetAllowedTransitions_InProgressAdministrator_ReturnsExpectedStatuses()
    {
        // Act
        var result = WorkOrderStatusService.GetAllowedTransitions(
            WorkOrderStatus.InProgress,
            true);

        // Assert
        Assert.Equal(2, result.Count);
        Assert.Contains(WorkOrderStatus.Completed, result);
        Assert.Contains(WorkOrderStatus.Cancelled, result);
    }

    // Allowed transitions for technicians

    [Fact]
    public void GetAllowedTransitions_OpenTechnician_ReturnsInProgress()
    {
        // Act
        var result = WorkOrderStatusService.GetAllowedTransitions(
            WorkOrderStatus.Open,
            false);

        // Assert
        Assert.Single(result);
        Assert.Contains(WorkOrderStatus.InProgress, result);
    }

    [Fact]
    public void GetAllowedTransitions_InProgressTechnician_ReturnsCompleted()
    {
        // Act
        var result = WorkOrderStatusService.GetAllowedTransitions(
            WorkOrderStatus.InProgress,
            false);

        // Assert
        Assert.Single(result);
        Assert.Contains(WorkOrderStatus.Completed, result);
    }

    [Theory]
    [InlineData(WorkOrderStatus.Completed, true)]
    [InlineData(WorkOrderStatus.Completed, false)]
    [InlineData(WorkOrderStatus.Cancelled, true)]
    [InlineData(WorkOrderStatus.Cancelled, false)]
    public void GetAllowedTransitions_TerminalStatus_ReturnsEmptyCollection(
        WorkOrderStatus status,
        bool isAdministrator)
    {
        // Act
        var result = WorkOrderStatusService.GetAllowedTransitions(
            status,
            isAdministrator);

        // Assert
        Assert.Empty(result);
    }

    // Completion notes requirements

    [Theory]
    [InlineData(WorkOrderStatus.Completed, true)]
    [InlineData(WorkOrderStatus.Open, false)]
    [InlineData(WorkOrderStatus.InProgress, false)]
    [InlineData(WorkOrderStatus.Cancelled, false)]
    public void RequiresCompletionNotes_ReturnsExpectedResult(
        WorkOrderStatus status,
        bool expected)
    {
        // Act
        var result =
            WorkOrderStatusService.RequiresCompletionNotes(status);

        // Assert
        Assert.Equal(expected, result);
    }

    // Completion notes validation

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("     ")]
    [InlineData("\t\r\n")]
    public void HasValidCompletionNotes_EmptyNotes_ReturnsFalse(
        string? notes)
    {
        // Act
        var result =
            WorkOrderStatusService.HasValidCompletionNotes(notes);

        // Assert
        Assert.False(result);
    }

    [Fact]
    public void HasValidCompletionNotes_ValidNotes_ReturnsTrue()
    {
        // Arrange
        var notes =
            "Equipment inspected and operational safety verified.";

        // Act
        var result =
            WorkOrderStatusService.HasValidCompletionNotes(notes);

        // Assert
        Assert.True(result);
    }

    // Boundary value testing

    [Theory]
    [InlineData(1, true)]
    [InlineData(1999, true)]
    [InlineData(2000, true)]
    [InlineData(2001, false)]
    public void HasValidCompletionNotes_BoundaryLength_ReturnsExpectedResult(
        int length,
        bool expected)
    {
        // Arrange
        var notes = new string('A', length);

        // Act
        var result =
            WorkOrderStatusService.HasValidCompletionNotes(notes);

        // Assert
        Assert.Equal(expected, result);
    }

    [Fact]
    public void HasValidCompletionNotes_WhitespaceAroundValidNotes_ReturnsTrue()
    {
        // Arrange
        var notes = "  " + new string('A', 2000) + "  ";

        // Act
        var result =
            WorkOrderStatusService.HasValidCompletionNotes(notes);

        // Assert
        Assert.True(result);
    }
}