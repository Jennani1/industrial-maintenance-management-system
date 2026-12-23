using MaintenanceManagement.Web.Models;

namespace MaintenanceManagement.Web.ViewModels;

public class TechnicianDashboardViewModel
{
    // Technician information
    public string TechnicianName { get; set; } = string.Empty;

    // Assigned work order overview
    public int TotalAssignedWorkOrders { get; set; }

    public int OpenWorkOrders { get; set; }

    public int InProgressWorkOrders { get; set; }

    public int CompletedWorkOrders { get; set; }

    public int CancelledWorkOrders { get; set; }

    public int OverdueWorkOrders { get; set; }

    public int DueTodayWorkOrders { get; set; }

    // Active work order priorities
    public int LowPriorityWorkOrders { get; set; }

    public int MediumPriorityWorkOrders { get; set; }

    public int HighPriorityWorkOrders { get; set; }

    public int CriticalPriorityWorkOrders { get; set; }

    // Calculated values
    public int ActiveWorkOrders =>
        OpenWorkOrders + InProgressWorkOrders;

    public double CompletionRate
    {
        get
        {
            var relevantWorkOrders =
                TotalAssignedWorkOrders - CancelledWorkOrders;

            if (relevantWorkOrders <= 0)
            {
                return 0;
            }

            return Math.Round(
                (double)CompletedWorkOrders /
                relevantWorkOrders * 100,
                1);
        }
    }

    // Personal maintenance tasks
    public IReadOnlyList<WorkOrder> UrgentWorkOrders
    { get; set; } = Array.Empty<WorkOrder>();

    public IReadOnlyList<WorkOrder> UpcomingTasks
    { get; set; } = Array.Empty<WorkOrder>();

    public IReadOnlyList<WorkOrder> RecentCompletedWork
    { get; set; } = Array.Empty<WorkOrder>();

    // Dashboard information
    public DateTime LastUpdatedAt { get; set; }
        = DateTime.UtcNow;
}