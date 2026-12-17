using System.ComponentModel.DataAnnotations;

namespace MaintenanceManagement.Web.Models;

public class Asset
{
    public int Id { get; set; }

    [Required]
    [StringLength(100)]
    public string Name { get; set; } = string.Empty;

    [Required]
    [StringLength(50)]
    public string AssetNumber { get; set; } = string.Empty;

    [Required]
    [StringLength(100)]
    public string Category { get; set; } = string.Empty;

    [Required]
    [StringLength(150)]
    public string Location { get; set; } = string.Empty;

    [StringLength(100)]
    public string? Manufacturer { get; set; }

    [StringLength(100)]
    public string? SerialNumber { get; set; }

    [StringLength(1000)]
    public string? Description { get; set; }

    public DateTime? InstallationDate { get; set; }

    public AssetStatus Status { get; set; } = AssetStatus.Operational;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}