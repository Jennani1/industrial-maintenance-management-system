using MaintenanceManagement.Web.Data;
using MaintenanceManagement.Web.Models;
using MaintenanceManagement.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace MaintenanceManagement.Web.Controllers;

[Authorize(Roles = AppRoles.Administrator + "," + AppRoles.Technician)]
public class MaintenanceHistoryController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<IdentityUser> _userManager;
    private readonly ILogger<MaintenanceHistoryController> _logger;

    public MaintenanceHistoryController(
        ApplicationDbContext context,
        UserManager<IdentityUser> userManager,
        ILogger<MaintenanceHistoryController> logger)
    {
        _context = context;
        _userManager = userManager;
        _logger = logger;
    }

    [HttpGet]
    public async Task<IActionResult> Index(
        string? searchString,
        int? assetId,
        MaintenanceType? maintenanceType,
        string? technicianId,
        DateTime? startDate,
        DateTime? endDate)
    {
        var isAdministrator =
            User.IsInRole(AppRoles.Administrator);

        var userId = _userManager.GetUserId(User);

        if (string.IsNullOrWhiteSpace(userId))
        {
            return Forbid();
        }

        // Validate filter parameters

        if (!ModelState.IsValid)
        {
            return BadRequest("Invalid filter parameters.");
        }

        if (maintenanceType.HasValue &&
            !Enum.IsDefined(maintenanceType.Value))
        {
            return BadRequest("Invalid maintenance type.");
        }

        if (assetId.HasValue && assetId.Value <= 0)
        {
            return BadRequest("Invalid equipment identifier.");
        }

        if (startDate.HasValue &&
            endDate.HasValue &&
            startDate.Value.Date > endDate.Value.Date)
        {
            return BadRequest(
                "The start date cannot be later than the end date.");
        }

        if (!isAdministrator &&
            !string.IsNullOrWhiteSpace(technicianId))
        {
            return Forbid();
        }

        if (isAdministrator &&
            !string.IsNullOrWhiteSpace(technicianId))
        {
            var technician =
                await _userManager.FindByIdAsync(technicianId);

            if (technician == null ||
                !await _userManager.IsInRoleAsync(
                    technician,
                    AppRoles.Technician))
            {
                return BadRequest("Invalid technician.");
            }
        }

        // Base query: completed maintenance only

        var historyQuery = _context.WorkOrders
            .AsNoTracking()
            .Where(w => w.Status == WorkOrderStatus.Completed);

        // Resource-level authorization

        if (!isAdministrator)
        {
            historyQuery = historyQuery.Where(
                w => w.AssignedTechnicianId == userId);
        }

        // Calculate statistics before applying filters

        var totalCompletedWorkOrders =
            await historyQuery.CountAsync();

        var preventiveMaintenanceCount =
            await historyQuery.CountAsync(
                w => w.MaintenanceType ==
                     MaintenanceType.Preventive);

        var correctiveMaintenanceCount =
            await historyQuery.CountAsync(
                w => w.MaintenanceType ==
                     MaintenanceType.Corrective);

        var maintainedAssetsCount =
            await historyQuery
                .Select(w => w.AssetId)
                .Distinct()
                .CountAsync();

        // Apply search and filters

        var filteredQuery = historyQuery;

        searchString = searchString?.Trim();

        if (!string.IsNullOrWhiteSpace(searchString))
        {
            var searchTerm =
                searchString.ToLowerInvariant();

            filteredQuery = filteredQuery.Where(w =>
                w.Title.ToLower().Contains(searchTerm) ||
                w.Description.ToLower().Contains(searchTerm) ||
                w.Asset.Name.ToLower().Contains(searchTerm) ||
                w.Asset.AssetNumber.ToLower().Contains(searchTerm) ||
                (w.CompletionNotes != null &&
                 w.CompletionNotes.ToLower().Contains(searchTerm)));
        }

        if (assetId.HasValue)
        {
            filteredQuery = filteredQuery.Where(
                w => w.AssetId == assetId.Value);
        }

        if (maintenanceType.HasValue)
        {
            filteredQuery = filteredQuery.Where(
                w => w.MaintenanceType == maintenanceType.Value);
        }

        if (isAdministrator &&
            !string.IsNullOrWhiteSpace(technicianId))
        {
            filteredQuery = filteredQuery.Where(
                w => w.AssignedTechnicianId == technicianId);
        }

        if (startDate.HasValue)
        {
            var start = startDate.Value.Date;

            filteredQuery = filteredQuery.Where(
                w => w.CompletedAt.HasValue &&
                     w.CompletedAt.Value >= start);
        }

        if (endDate.HasValue)
        {
            var end = endDate.Value.Date;

            if (end < DateTime.MaxValue.Date)
            {
                var exclusiveEnd = end.AddDays(1);

                filteredQuery = filteredQuery.Where(
                    w => w.CompletedAt.HasValue &&
                         w.CompletedAt.Value < exclusiveEnd);
            }
            else
            {
                filteredQuery = filteredQuery.Where(
                    w => w.CompletedAt.HasValue);
            }
        }

        // Retrieve maintenance records

        var maintenanceRecords = await filteredQuery
            .Include(w => w.Asset)
            .Include(w => w.AssignedTechnician)
            .OrderByDescending(w => w.CompletedAt)
            .ThenByDescending(w => w.Id)
            .ToListAsync();

        // Populate equipment filter options

        var accessibleAssets = await historyQuery
            .Select(w => new
            {
                w.AssetId,
                w.Asset.AssetNumber,
                w.Asset.Name
            })
            .Distinct()
            .OrderBy(a => a.Name)
            .ToListAsync();

        var assetOptions = accessibleAssets
            .Select(a => new SelectListItem
            {
                Value = a.AssetId.ToString(),
                Text = $"{a.AssetNumber} - {a.Name}",
                Selected = a.AssetId == assetId
            })
            .ToList();

        // Populate technician filter options

        var technicianOptions = new List<SelectListItem>();

        if (isAdministrator)
        {
            var technicians =
                await _userManager.GetUsersInRoleAsync(
                    AppRoles.Technician);

            technicianOptions = technicians
                .OrderBy(t => t.Email)
                .Select(t => new SelectListItem
                {
                    Value = t.Id,
                    Text = t.Email ?? t.UserName ?? t.Id,
                    Selected = t.Id == technicianId
                })
                .ToList();
        }

        // Populate view model

        var viewModel = new MaintenanceHistoryViewModel
        {
            MaintenanceRecords = maintenanceRecords,

            SearchString = searchString,
            AssetId = assetId,
            MaintenanceType = maintenanceType,
            TechnicianId = technicianId,
            StartDate = startDate?.Date,
            EndDate = endDate?.Date,

            Assets = assetOptions,
            Technicians = technicianOptions,

            TotalCompletedWorkOrders =
                totalCompletedWorkOrders,

            PreventiveMaintenanceCount =
                preventiveMaintenanceCount,

            CorrectiveMaintenanceCount =
                correctiveMaintenanceCount,

            MaintainedAssetsCount =
                maintainedAssetsCount,

            FilteredRecordCount =
                maintenanceRecords.Count,

            LastUpdatedAt = DateTime.UtcNow
        };

        _logger.LogDebug(
            "Maintenance history accessed by user {UserId}. " +
            "Returned {RecordCount} records.",
            userId,
            maintenanceRecords.Count);

        return View(viewModel);
    }
}
