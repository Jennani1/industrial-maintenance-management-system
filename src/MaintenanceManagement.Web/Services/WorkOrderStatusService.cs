using MaintenanceManagement.Web.Models;

namespace MaintenanceManagement.Web.Services;

public static class WorkOrderStatusService
{
    public static bool IsTerminal(WorkOrderStatus status)
    {
        return status == WorkOrderStatus.Completed ||
               status == WorkOrderStatus.Cancelled;
    }

    public static bool CanTransition(
        WorkOrderStatus currentStatus,
        WorkOrderStatus newStatus,
        bool isAdministrator)
    {
        if (!Enum.IsDefined(currentStatus) ||
            !Enum.IsDefined(newStatus))
        {
            return false;
        }

        if (IsTerminal(currentStatus))
        {
            return false;
        }

        if (currentStatus == newStatus)
        {
            return false;
        }

        return (currentStatus, newStatus) switch
        {
            (WorkOrderStatus.Open,
             WorkOrderStatus.InProgress) => true,

            (WorkOrderStatus.InProgress,
             WorkOrderStatus.Completed) => true,

            (WorkOrderStatus.Open,
             WorkOrderStatus.Cancelled) => isAdministrator,

            (WorkOrderStatus.InProgress,
             WorkOrderStatus.Cancelled) => isAdministrator,

            _ => false
        };
    }

    public static IReadOnlyList<WorkOrderStatus> GetAllowedTransitions(
        WorkOrderStatus currentStatus,
        bool isAdministrator)
    {
        return Enum.GetValues<WorkOrderStatus>()
            .Where(newStatus => CanTransition(
                currentStatus,
                newStatus,
                isAdministrator))
            .ToList();
    }

    public static bool RequiresCompletionNotes(
        WorkOrderStatus newStatus)
    {
        return newStatus == WorkOrderStatus.Completed;
    }

    public static bool HasValidCompletionNotes(
        string? completionNotes)
    {
        return !string.IsNullOrWhiteSpace(completionNotes) &&
               completionNotes.Trim().Length <= 2000;
    }
}