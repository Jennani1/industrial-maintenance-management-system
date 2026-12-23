using System.Diagnostics;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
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
    private readonly UserManager<IdentityUser> _userManager;
    private readonly ILogger<HomeController> _logger;

    public HomeController(
        ApplicationDbContext context,
        UserManager<IdentityUser> userManager,
        ILogger<HomeController> logger)
    {
        _context = context;
        _userManager = userManager;
        _logger = logger;
    }

    // Role-specific dashboard routing
    public IActionResult Index()
    {
        if (User.IsInRole(AppRoles.Administrator))
        {
            return RedirectToAction(nameof(AdminDashboard));
        }

        if (User.IsInRole(AppRoles.Technician))
        {
            return RedirectToAction(nameof(TechnicianDashboard));
        }

        return Forbid();
    }

    // ========================================
    // Administrator Dashboard
    // ========================================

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

        // Recent work orders
        var recentWorkOrders = await workOrders
            .Include(w => w.Asset)
            .Include(w => w.AssignedTechnician)
            .OrderByDescending(w => w.CreatedAt)
            .ThenByDescending(w => w.Id)
            .Take(5)
            .ToListAsync();

        // Upcoming preventive maintenance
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

        var viewModel = new AdminDashboardViewModel
        {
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

            RecentWorkOrders = recentWorkOrders,

            UpcomingMaintenance = upcomingMaintenance,

            LastUpdatedAt = now
        };

        _logger.LogDebug(
            "Administrator dashboard loaded.");

        return View(viewModel);
    }

    // ========================================
    // Technician Dashboard
    // ========================================

    [Authorize(Roles = AppRoles.Technician)]
    public async Task<IActionResult> TechnicianDashboard()
    {
        var technician = await _userManager.GetUserAsync(User);

        if (technician == null)
        {
            return Forbid();
        }

        var now = DateTime.UtcNow;
        var today = now.Date;
        var tomorrow = today.AddDays(1);

        // Only retrieve work orders assigned
        // to the authenticated technician.
        var assignedWorkOrders = _context.WorkOrders
            .AsNoTracking()
            .Where(w =>
                w.AssignedTechnicianId == technician.Id);

        var activeWorkOrders = assignedWorkOrders
            .Where(w =>
                w.Status == WorkOrderStatus.Open ||
                w.Status == WorkOrderStatus.InProgress);

        // Personal work order statistics
        var workOrderStatistics = await assignedWorkOrders
            .GroupBy(w => w.Status)
            .Select(g => new
            {
                Status = g.Key,
                Count = g.Count()
            })
            .ToDictionaryAsync(
                x => x.Status,
                x => x.Count);

        // Personal priority statistics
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

        // Overdue active work orders
        var overdueWorkOrders = await activeWorkOrders
            .CountAsync(w =>
                w.DueDate.HasValue &&
                w.DueDate.Value < today);

        // Active work orders due today
        var dueTodayWorkOrders = await activeWorkOrders
            .CountAsync(w =>
                w.DueDate.HasValue &&
                w.DueDate.Value >= today &&
                w.DueDate.Value < tomorrow);

        // High and critical priority work orders
        var urgentWorkOrders = await activeWorkOrders
            .Include(w => w.Asset)
            .Where(w =>
                w.Priority == WorkOrderPriority.High ||
                w.Priority == WorkOrderPriority.Critical)
            .OrderByDescending(w => w.Priority)
            .ThenBy(w => w.DueDate == null)
            .ThenBy(w => w.DueDate)
            .ThenBy(w => w.Id)
            .Take(5)
            .ToListAsync();

        // Upcoming assigned maintenance tasks
        var upcomingTasks = await activeWorkOrders
            .Include(w => w.Asset)
            .Where(w =>
                w.DueDate.HasValue &&
                w.DueDate.Value >= today)
            .OrderBy(w => w.DueDate)
            .ThenByDescending(w => w.Priority)
            .ThenBy(w => w.Id)
            .Take(5)
            .ToListAsync();

        // Recently completed assigned work orders
        var recentCompletedWork = await assignedWorkOrders
            .Include(w => w.Asset)
            .Where(w =>
                w.Status == WorkOrderStatus.Completed)
            .OrderByDescending(w => w.CompletedAt)
            .ThenByDescending(w => w.Id)
            .Take(5)
            .ToListAsync();

        // Populate technician dashboard ViewModel
        var viewModel = new TechnicianDashboardViewModel
        {
            TechnicianName =
                technician.UserName ??
                technician.Email ??
                "Technician",

            TotalAssignedWorkOrders =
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

            DueTodayWorkOrders = dueTodayWorkOrders,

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

            UrgentWorkOrders = urgentWorkOrders,

            UpcomingTasks = upcomingTasks,

            RecentCompletedWork = recentCompletedWork,

            LastUpdatedAt = now
        };

        _logger.LogDebug(
            "Technician dashboard loaded for user {UserId}.",
            technician.Id);

        return View(viewModel);
    }

    // ========================================
    // General pages
    // ========================================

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