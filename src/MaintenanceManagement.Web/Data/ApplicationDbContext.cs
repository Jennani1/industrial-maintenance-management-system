using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using MaintenanceManagement.Web.Models;

namespace MaintenanceManagement.Web.Data;

public class ApplicationDbContext : IdentityDbContext
{
    public ApplicationDbContext(
        DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<Asset> Assets => Set<Asset>();

    public DbSet<WorkOrder> WorkOrders => Set<WorkOrder>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        // Asset configuration
        builder.Entity<Asset>()
            .HasIndex(a => a.AssetNumber)
            .IsUnique();

        // Work order - Asset relationship
        builder.Entity<WorkOrder>()
            .HasOne(w => w.Asset)
            .WithMany()
            .HasForeignKey(w => w.AssetId)
            .OnDelete(DeleteBehavior.Restrict);

        // Work order - Assigned technician relationship
        builder.Entity<WorkOrder>()
            .HasOne(w => w.AssignedTechnician)
            .WithMany()
            .HasForeignKey(w => w.AssignedTechnicianId)
            .OnDelete(DeleteBehavior.Restrict);

        // Work order - Created by relationship
        builder.Entity<WorkOrder>()
            .HasOne(w => w.CreatedBy)
            .WithMany()
            .HasForeignKey(w => w.CreatedById)
            .OnDelete(DeleteBehavior.Restrict);

        // Work order indexes
        builder.Entity<WorkOrder>()
            .HasIndex(w => w.Status);

        builder.Entity<WorkOrder>()
            .HasIndex(w => w.Priority);

        builder.Entity<WorkOrder>()
            .HasIndex(w => w.DueDate);

        // Optimistic concurrency protection
        builder.Entity<WorkOrder>()
            .Property(w => w.Status)
            .IsConcurrencyToken();

        builder.Entity<WorkOrder>()
            .Property(w => w.AssignedTechnicianId)
            .IsConcurrencyToken();
    }
}