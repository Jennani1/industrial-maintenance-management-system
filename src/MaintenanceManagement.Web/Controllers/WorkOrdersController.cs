using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using MaintenanceManagement.Web.Data;
using MaintenanceManagement.Web.Models;
using MaintenanceManagement.Web.Services;

namespace MaintenanceManagement.Web.Controllers;

[Authorize(Roles = AppRoles.Administrator + "," + AppRoles.Technician)]
public class WorkOrdersController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<IdentityUser> _userManager;
    private readonly ILogger<WorkOrdersController> _logger;

    public WorkOrdersController(
        ApplicationDbContext context,
        UserManager<IdentityUser> userManager,
        ILogger<WorkOrdersController> logger)
    {
        _context = context;
        _userManager = userManager;
        _logger = logger;
    }

    // GET: WorkOrders
    public async Task<IActionResult> Index(
        MaintenanceType? maintenanceType,
        string? technicianId,
        WorkOrderPriority? priority,
        WorkOrderStatus? status)
    {
        if (!ModelState.IsValid ||
            (maintenanceType.HasValue &&
             !Enum.IsDefined(maintenanceType.Value)) ||
            (priority.HasValue &&
             !Enum.IsDefined(priority.Value)) ||
            (status.HasValue &&
             !Enum.IsDefined(status.Value)))
        {
            return BadRequest("Invalid filter parameter.");
        }

        var query = GetAccessibleWorkOrders();

        if (maintenanceType.HasValue)
        {
            query = query.Where(w =>
                w.MaintenanceType == maintenanceType.Value);
        }

        if (priority.HasValue)
        {
            query = query.Where(w =>
                w.Priority == priority.Value);
        }

        if (status.HasValue)
        {
            query = query.Where(w =>
                w.Status == status.Value);
        }

        if (User.IsInRole(AppRoles.Administrator))
        {
            if (technicianId == "unassigned")
            {
                query = query.Where(w =>
                    w.AssignedTechnicianId == null);
            }
            else if (!string.IsNullOrWhiteSpace(technicianId))
            {
                var technician =
                    await _userManager.FindByIdAsync(technicianId);

                if (technician == null ||
                    !await _userManager.IsInRoleAsync(
                        technician, AppRoles.Technician))
                {
                    return BadRequest("Invalid technician.");
                }

                query = query.Where(w =>
                    w.AssignedTechnicianId == technicianId);
            }

            await PopulateTechniciansAsync(technicianId);
        }
        else if (!string.IsNullOrWhiteSpace(technicianId))
        {
            return Forbid();
        }

        ViewData["CurrentMaintenanceType"] = maintenanceType;
        ViewData["CurrentTechnicianId"] = technicianId;
        ViewData["CurrentPriority"] = priority;
        ViewData["CurrentStatus"] = status;

        var workOrders = await query
            .OrderByDescending(w => w.CreatedAt)
            .ToListAsync();

        return View(workOrders);
    }

    // GET: WorkOrders/Details/5
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var workOrder = await GetAccessibleWorkOrders()
            .FirstOrDefaultAsync(w => w.Id == id);

        if (workOrder == null)
        {
            return NotFound();
        }

        PopulateAllowedTransitions(workOrder);

        return View(workOrder);
    }

    // GET: WorkOrders/Create
    [Authorize(Roles = AppRoles.Administrator)]
    public async Task<IActionResult> Create()
    {
        await PopulateAssetsAsync();
        await PopulateTechniciansAsync();

        return View(new WorkOrder());
    }

    // POST: WorkOrders/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = AppRoles.Administrator)]
    public async Task<IActionResult> Create(
        [Bind("Title,Description,AssetId,DueDate,MaintenanceType,AssignedTechnicianId,Priority")]
        WorkOrder workOrder)
    {
        var userId = _userManager.GetUserId(User);

        if (userId == null)
        {
            return Forbid();
        }

        ModelState.Remove(nameof(WorkOrder.Asset));
        ModelState.Remove(nameof(WorkOrder.CreatedBy));
        ModelState.Remove(nameof(WorkOrder.CreatedById));

        NormalizeWorkOrder(workOrder);

        await ValidateWorkOrderAsync(workOrder);

        if (!ModelState.IsValid)
        {
            await PopulateAssetsAsync(workOrder.AssetId);

            await PopulateTechniciansAsync(
                workOrder.AssignedTechnicianId);

            return View(workOrder);
        }

        workOrder.CreatedById = userId;
        workOrder.CreatedAt = DateTime.UtcNow;
        workOrder.Status = WorkOrderStatus.Open;
        workOrder.CompletedAt = null;
        workOrder.CompletionNotes = null;

        try
        {
            _context.WorkOrders.Add(workOrder);

            await _context.SaveChangesAsync();

            _logger.LogInformation(
                "Work order {WorkOrderId} created with priority {Priority}.",
                workOrder.Id,
                workOrder.Priority);

            TempData["SuccessMessage"] =
                "Work order created successfully.";

            return RedirectToAction(nameof(Index));
        }
        catch (DbUpdateException ex)
        {
            _logger.LogError(
                ex,
                "Failed to create work order.");

            ModelState.AddModelError(
                string.Empty,
                "Unable to create the work order.");
        }

        await PopulateAssetsAsync(workOrder.AssetId);

        await PopulateTechniciansAsync(
            workOrder.AssignedTechnicianId);

        return View(workOrder);
    }

    // GET: WorkOrders/Edit/5
    [Authorize(Roles = AppRoles.Administrator)]
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var workOrder = await _context.WorkOrders
            .FindAsync(id);

        if (workOrder == null)
        {
            return NotFound();
        }

        if (WorkOrderStatusService.IsTerminal(workOrder.Status))
        {
            return BadRequest(
                "This work order cannot be edited.");
        }

        await PopulateAssetsAsync(workOrder.AssetId);

        await PopulateTechniciansAsync(
            workOrder.AssignedTechnicianId);

        return View(workOrder);
    }

    // POST: WorkOrders/Edit/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = AppRoles.Administrator)]
    public async Task<IActionResult> Edit(int id)
    {
        var workOrder = await _context.WorkOrders
            .FindAsync(id);

        if (workOrder == null)
        {
            return NotFound();
        }

        if (WorkOrderStatusService.IsTerminal(workOrder.Status))
        {
            return BadRequest(
                "This work order cannot be edited.");
        }

        var previousTechnicianId =
            workOrder.AssignedTechnicianId;

        var previousPriority = workOrder.Priority;

        await TryUpdateModelAsync(
            workOrder,
            "",
            w => w.Title,
            w => w.Description,
            w => w.AssetId,
            w => w.DueDate,
            w => w.MaintenanceType,
            w => w.AssignedTechnicianId,
            w => w.Priority);

        ModelState.Remove(nameof(WorkOrder.Asset));
        ModelState.Remove(nameof(WorkOrder.CreatedBy));

        NormalizeWorkOrder(workOrder);

        await ValidateWorkOrderAsync(workOrder);

        if (ModelState.IsValid)
        {
            try
            {
                await _context.SaveChangesAsync();

                _logger.LogInformation(
                    "Work order {WorkOrderId} updated.",
                    workOrder.Id);

                if (previousTechnicianId !=
                    workOrder.AssignedTechnicianId)
                {
                    _logger.LogInformation(
                        "Technician assignment changed for work order {WorkOrderId}.",
                        workOrder.Id);
                }

                if (previousPriority != workOrder.Priority)
                {
                    _logger.LogInformation(
                        "Work order {WorkOrderId} priority changed from {PreviousPriority} to {NewPriority}.",
                        workOrder.Id,
                        previousPriority,
                        workOrder.Priority);
                }

                TempData["SuccessMessage"] =
                    "Work order updated successfully.";

                return RedirectToAction(nameof(Index));
            }
            catch (DbUpdateException ex)
            {
                _logger.LogError(
                    ex,
                    "Failed to update work order {WorkOrderId}.",
                    id);

                ModelState.AddModelError(
                    string.Empty,
                    "Unable to update the work order.");
            }
        }

        await PopulateAssetsAsync(workOrder.AssetId);

        await PopulateTechniciansAsync(
            workOrder.AssignedTechnicianId);

        return View(workOrder);
    }

    // POST: WorkOrders/UpdateStatus/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateStatus(
        int id,
        WorkOrderStatus? newStatus,
        string? completionNotes)
    {
        var workOrder = await GetAccessibleWorkOrders()
            .FirstOrDefaultAsync(w => w.Id == id);

        if (workOrder == null)
        {
            return NotFound();
        }

        var isAdministrator =
            User.IsInRole(AppRoles.Administrator);

        if (!ModelState.IsValid ||
            !newStatus.HasValue ||
            !Enum.IsDefined(newStatus.Value))
        {
            TempData["ErrorMessage"] =
                "Please select a valid work order status.";

            return RedirectToAction(
                nameof(Details),
                new { id });
        }

        if (!WorkOrderStatusService.CanTransition(
                workOrder.Status,
                newStatus.Value,
                isAdministrator))
        {
            TempData["ErrorMessage"] =
                "The requested status transition is not allowed.";

            return RedirectToAction(
                nameof(Details),
                new { id });
        }

        if (WorkOrderStatusService.RequiresCompletionNotes(
                newStatus.Value) &&
            !WorkOrderStatusService.HasValidCompletionNotes(
                completionNotes))
        {
            TempData["ErrorMessage"] =
                "Completion notes are required and must not exceed 2000 characters.";

            return RedirectToAction(
                nameof(Details),
                new { id });
        }

        var previousStatus = workOrder.Status;
        var previousTechnicianId =
            workOrder.AssignedTechnicianId;

        var completedAt =
            newStatus.Value == WorkOrderStatus.Completed
                ? (DateTime?)DateTime.UtcNow
                : null;

        var normalizedNotes =
            newStatus.Value == WorkOrderStatus.Completed
                ? completionNotes!.Trim()
                : null;

        try
        {
            // Update only if the status and assignment
            // have not changed since the authorization check.
            var affectedRows = await _context.WorkOrders
                .Where(w =>
                    w.Id == id &&
                    w.Status == previousStatus &&
                    w.AssignedTechnicianId == previousTechnicianId)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(
                        w => w.Status,
                        newStatus.Value)
                    .SetProperty(
                        w => w.CompletedAt,
                        completedAt)
                    .SetProperty(
                        w => w.CompletionNotes,
                        normalizedNotes));

            if (affectedRows == 0)
            {
                TempData["ErrorMessage"] =
                    "The work order has changed. Please reload and try again.";

                return RedirectToAction(
                    nameof(Details),
                    new { id });
            }

            _logger.LogInformation(
                "Work order {WorkOrderId} status changed from {PreviousStatus} to {NewStatus} by user {UserId}.",
                id,
                previousStatus,
                newStatus.Value,
                _userManager.GetUserId(User));

            TempData["SuccessMessage"] =
                "Work order status updated successfully.";
        }
        catch (DbUpdateException ex)
        {
            _logger.LogError(
                ex,
                "Failed to update status for work order {WorkOrderId}.",
                id);

            TempData["ErrorMessage"] =
                "Unable to update the work order status.";
        }

        return RedirectToAction(
            nameof(Details),
            new { id });
    }

    // Resource-level authorization
    private IQueryable<WorkOrder> GetAccessibleWorkOrders()
    {
        var query = _context.WorkOrders
            .AsNoTracking()
            .Include(w => w.Asset)
            .Include(w => w.AssignedTechnician)
            .Include(w => w.CreatedBy)
            .AsQueryable();

        if (!User.IsInRole(AppRoles.Administrator))
        {
            var userId = _userManager.GetUserId(User);

            query = query.Where(w =>
                userId != null &&
                w.AssignedTechnicianId == userId);
        }

        return query;
    }

    // Populate allowed status transitions
    private void PopulateAllowedTransitions(
        WorkOrder workOrder)
    {
        var isAdministrator =
            User.IsInRole(AppRoles.Administrator);

        ViewData["AllowedTransitions"] =
            WorkOrderStatusService.GetAllowedTransitions(
                workOrder.Status,
                isAdministrator);
    }

    // Populate equipment dropdown
    private async Task PopulateAssetsAsync(
        int? selectedAssetId = null)
    {
        var assets = await _context.Assets
            .AsNoTracking()
            .Where(a =>
                a.Status != AssetStatus.Decommissioned ||
                a.Id == selectedAssetId)
            .OrderBy(a => a.Name)
            .Select(a => new
            {
                a.Id,
                DisplayName =
                    a.AssetNumber + " - " + a.Name
            })
            .ToListAsync();

        ViewData["AssetId"] = new SelectList(
            assets,
            "Id",
            "DisplayName",
            selectedAssetId);
    }

    // Populate technician dropdown
    private async Task PopulateTechniciansAsync(
        string? selectedTechnicianId = null)
    {
        var technicians = await _userManager
            .GetUsersInRoleAsync(AppRoles.Technician);

        var technicianList = technicians
            .OrderBy(t => t.Email)
            .Select(t => new
            {
                t.Id,
                DisplayName =
                    t.Email ?? t.UserName ?? t.Id
            })
            .ToList();

        ViewData["Technicians"] = new SelectList(
            technicianList,
            "Id",
            "DisplayName",
            selectedTechnicianId);
    }

    // Normalize user input
    private static void NormalizeWorkOrder(
        WorkOrder workOrder)
    {
        workOrder.Title =
            workOrder.Title?.Trim() ?? string.Empty;

        workOrder.Description =
            workOrder.Description?.Trim() ?? string.Empty;

        workOrder.AssignedTechnicianId =
            string.IsNullOrWhiteSpace(
                workOrder.AssignedTechnicianId)
                ? null
                : workOrder.AssignedTechnicianId.Trim();
    }

    // Server-side validation
    private async Task ValidateWorkOrderAsync(
        WorkOrder workOrder)
    {
        if (string.IsNullOrWhiteSpace(workOrder.Title))
        {
            ModelState.AddModelError(
                nameof(WorkOrder.Title),
                "Work order title is required.");
        }

        if (string.IsNullOrWhiteSpace(workOrder.Description))
        {
            ModelState.AddModelError(
                nameof(WorkOrder.Description),
                "Description is required.");
        }

        if (!Enum.IsDefined(workOrder.MaintenanceType))
        {
            ModelState.AddModelError(
                nameof(WorkOrder.MaintenanceType),
                "Please select a valid maintenance type.");
        }

        if (!Enum.IsDefined(workOrder.Priority))
        {
            ModelState.AddModelError(
                nameof(WorkOrder.Priority),
                "Please select a valid priority.");
        }

        var assetExists = await _context.Assets
            .AnyAsync(a =>
                a.Id == workOrder.AssetId &&
                a.Status != AssetStatus.Decommissioned);

        if (!assetExists)
        {
            ModelState.AddModelError(
                nameof(WorkOrder.AssetId),
                "Please select valid and active equipment.");
        }

        if (!string.IsNullOrWhiteSpace(
            workOrder.AssignedTechnicianId))
        {
            var technician = await _userManager
                .FindByIdAsync(
                    workOrder.AssignedTechnicianId);

            if (technician == null ||
                !await _userManager.IsInRoleAsync(
                    technician, AppRoles.Technician))
            {
                ModelState.AddModelError(
                    nameof(WorkOrder.AssignedTechnicianId),
                    "Please select a valid technician.");
            }
        }
    }
}