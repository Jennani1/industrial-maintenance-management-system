using MaintenanceManagement.Web.Models;

namespace MaintenanceManagement.Web.ViewModels;

public class AdminDashboardViewModel
{
    // Equipment overview
    public int TotalAssets { get; set; }

    public int OperationalAssets { get; set; }

    public int AssetsUnderMaintenance { get; set; }

    public int OutOfServiceAssets { get; set; }

    public int DecommissionedAssets { get; set; }

    // Work order overview
    public int TotalWorkOrders { get; set; }

    public int OpenWorkOrders { get; set; }

    public int InProgressWorkOrders { get; set; }

    public int CompletedWorkOrders { get; set; }

    public int CancelledWorkOrders { get; set; }

    public int OverdueWorkOrders { get; set; }

    public int UnassignedWorkOrders { get; set; }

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
                TotalWorkOrders - CancelledWorkOrders;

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

    // Recent and upcoming maintenance
    public IReadOnlyList<WorkOrder> RecentWorkOrders
    { get; set; } = Array.Empty<WorkOrder>();

    public IReadOnlyList<WorkOrder> UpcomingMaintenance
    { get; set; } = Array.Empty<WorkOrder>();

    // Dashboard information
    public DateTime LastUpdatedAt { get; set; }
        = DateTime.UtcNow;
}