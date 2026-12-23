using MaintenanceManagement.Web.Models;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace MaintenanceManagement.Web.ViewModels;

public class MaintenanceHistoryViewModel
{
    // Maintenance history records
    public IReadOnlyList<WorkOrder> MaintenanceRecords
    { get; set; } = Array.Empty<WorkOrder>();

    // Search and filter parameters
    public string? SearchString { get; set; }

    public int? AssetId { get; set; }

    public MaintenanceType? MaintenanceType { get; set; }

    public string? TechnicianId { get; set; }

    public DateTime? StartDate { get; set; }

    public DateTime? EndDate { get; set; }

    // Filter options
    public IReadOnlyList<SelectListItem> Assets
    { get; set; } = Array.Empty<SelectListItem>();

    public IReadOnlyList<SelectListItem> Technicians
    { get; set; } = Array.Empty<SelectListItem>();

    // Maintenance statistics
    public int TotalCompletedWorkOrders { get; set; }

    public int PreventiveMaintenanceCount { get; set; }

    public int CorrectiveMaintenanceCount { get; set; }

    public int MaintainedAssetsCount { get; set; }

    public int FilteredRecordCount { get; set; }

    // Calculated statistics
    public double PreventiveMaintenanceRate
    {
        get
        {
            if (TotalCompletedWorkOrders == 0)
            {
                return 0;
            }

            return Math.Round(
                (double)PreventiveMaintenanceCount /
                TotalCompletedWorkOrders * 100,
                1);
        }
    }

    // Filter state
    public bool HasActiveFilters =>
        !string.IsNullOrWhiteSpace(SearchString) ||
        AssetId.HasValue ||
        MaintenanceType.HasValue ||
        !string.IsNullOrWhiteSpace(TechnicianId) ||
        StartDate.HasValue ||
        EndDate.HasValue;

    // History information
    public DateTime LastUpdatedAt { get; set; }
        = DateTime.UtcNow;
}
