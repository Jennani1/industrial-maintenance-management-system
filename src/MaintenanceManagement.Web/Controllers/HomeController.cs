using System.Diagnostics;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MaintenanceManagement.Web.Data;
using MaintenanceManagement.Web.Models;
using MaintenanceManagement.Web.ViewModels;

namespace MaintenanceManagement.Web.Controllers;

[Authorize(Roles = AppRoles.Administrator + "," + AppRoles.Technician)]
public class HomeController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly ILogger<HomeController> _logger;

    public HomeController(
        ApplicationDbContext context,
        ILogger<HomeController> logger)
    {
        _context = context;
        _logger = logger;
    }

    // Role-specific dashboard routing
    public IActionResult Index()
    {
        if (User.IsInRole(AppRoles.Administrator))
        {
            return RedirectToAction(nameof(AdminDashboard));
        }

        return View();
    }

    // Administrator Dashboard
    [Authorize(Roles = AppRoles.Administrator)]
    public async Task<IActionResult> AdminDashboard()
    {
        var now = DateTime.UtcNow;
        var today = now.Date;

        var assets = _context.Assets.AsNoTracking();

        var workOrders = _context.WorkOrders.AsNoTracking();

        var activeWorkOrders = workOrders.Where(w =>
            w.Status == WorkOrderStatus.Open ||
            w.Status == WorkOrderStatus.InProgress);

        // Equipment statistics
        var assetStatistics = await assets
            .GroupBy(a => a.Status)
            .Select(g => new
            {
                Status = g.Key,
                Count = g.Count()
            })
            .ToDictionaryAsync(
                x => x.Status,
                x => x.Count);

        // Work order statistics
        var workOrderStatistics = await workOrders
            .GroupBy(w => w.Status)
            .Select(g => new
            {
                Status = g.Key,
                Count = g.Count()
            })
            .ToDictionaryAsync(
                x => x.Status,
                x => x.Count);

        // Active priority statistics
        var priorityStatistics = await activeWorkOrders
            .GroupBy(w => w.Priority)
            .Select(g => new
            {
                Priority = g.Key,
                Count = g.Count()
            })
            .ToDictionaryAsync(
                x => x.Priority,
                x => x.Count);

        // Overdue work orders
        var overdueWorkOrders = await activeWorkOrders
            .CountAsync(w =>
                w.DueDate.HasValue &&
                w.DueDate.Value < today);

        // Unassigned active work orders
        var unassignedWorkOrders = await activeWorkOrders
            .CountAsync(w =>
                w.AssignedTechnicianId == null);

        // Five most recently created work orders
        var recentWorkOrders = await workOrders
            .Include(w => w.Asset)
            .Include(w => w.AssignedTechnician)
            .OrderByDescending(w => w.CreatedAt)
            .ThenByDescending(w => w.Id)
            .Take(5)
            .ToListAsync();

        // Five upcoming preventive maintenance tasks
        var upcomingMaintenance = await activeWorkOrders
            .Include(w => w.Asset)
            .Include(w => w.AssignedTechnician)
            .Where(w =>
                w.MaintenanceType == MaintenanceType.Preventive &&
                w.DueDate.HasValue &&
                w.DueDate.Value >= today)
            .OrderBy(w => w.DueDate)
            .ThenBy(w => w.Id)
            .Take(5)
            .ToListAsync();

        // Populate dashboard ViewModel
        var viewModel = new AdminDashboardViewModel
        {
            // Equipment overview
            TotalAssets =
                assetStatistics.Values.Sum(),

            OperationalAssets =
                assetStatistics.GetValueOrDefault(
                    AssetStatus.Operational),

            AssetsUnderMaintenance =
                assetStatistics.GetValueOrDefault(
                    AssetStatus.UnderMaintenance),

            OutOfServiceAssets =
                assetStatistics.GetValueOrDefault(
                    AssetStatus.OutOfService),

            DecommissionedAssets =
                assetStatistics.GetValueOrDefault(
                    AssetStatus.Decommissioned),

            // Work order overview
            TotalWorkOrders =
                workOrderStatistics.Values.Sum(),

            OpenWorkOrders =
                workOrderStatistics.GetValueOrDefault(
                    WorkOrderStatus.Open),

            InProgressWorkOrders =
                workOrderStatistics.GetValueOrDefault(
                    WorkOrderStatus.InProgress),

            CompletedWorkOrders =
                workOrderStatistics.GetValueOrDefault(
                    WorkOrderStatus.Completed),

            CancelledWorkOrders =
                workOrderStatistics.GetValueOrDefault(
                    WorkOrderStatus.Cancelled),

            OverdueWorkOrders = overdueWorkOrders,

            UnassignedWorkOrders = unassignedWorkOrders,

            // Priority overview
            LowPriorityWorkOrders =
                priorityStatistics.GetValueOrDefault(
                    WorkOrderPriority.Low),

            MediumPriorityWorkOrders =
                priorityStatistics.GetValueOrDefault(
                    WorkOrderPriority.Medium),

            HighPriorityWorkOrders =
                priorityStatistics.GetValueOrDefault(
                    WorkOrderPriority.High),

            CriticalPriorityWorkOrders =
                priorityStatistics.GetValueOrDefault(
                    WorkOrderPriority.Critical),

            // Maintenance planning
            RecentWorkOrders = recentWorkOrders,

            UpcomingMaintenance = upcomingMaintenance,

            LastUpdatedAt = now
        };

        _logger.LogDebug(
            "Administrator dashboard loaded.");

        return View(viewModel);
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [AllowAnonymous]
    [ResponseCache(
        Duration = 0,
        Location = ResponseCacheLocation.None,
        NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel
        {
            RequestId =
                Activity.Current?.Id ??
                HttpContext.TraceIdentifier
        });
    }
}