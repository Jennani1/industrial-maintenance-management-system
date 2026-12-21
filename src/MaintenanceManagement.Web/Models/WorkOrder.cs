using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace MaintenanceManagement.Web.Models;

public class WorkOrder
{
    public int Id { get; set; }

    [Required]
    [StringLength(150)]
    public string Title { get; set; } = string.Empty;

    [Required]
    [StringLength(2000)]
    public string Description { get; set; } = string.Empty;

    // Associated equipment
    public int AssetId { get; set; }

    public Asset Asset { get; set; } = null!;

    // Maintenance classification
    public MaintenanceType MaintenanceType { get; set; }
        = MaintenanceType.Corrective;

    public WorkOrderPriority Priority { get; set; }
        = WorkOrderPriority.Medium;

    public WorkOrderStatus Status { get; set; }
        = WorkOrderStatus.Open;

    // Assigned technician
    public string? AssignedTechnicianId { get; set; }

    public IdentityUser? AssignedTechnician { get; set; }

    // Created by
    [Required]
    public string CreatedById { get; set; } = string.Empty;

    public IdentityUser CreatedBy { get; set; } = null!;

    // Work order dates
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime? DueDate { get; set; }

    public DateTime? CompletedAt { get; set; }

    // Maintenance documentation
    [StringLength(2000)]
    public string? CompletionNotes { get; set; }
}