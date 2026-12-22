using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using MaintenanceManagement.Web.Data;
using MaintenanceManagement.Web.Models;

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
        MaintenanceType? maintenanceType)
    {
        if (!ModelState.IsValid ||
            (maintenanceType.HasValue &&
             !Enum.IsDefined(maintenanceType.Value)))
        {
            return BadRequest("Invalid maintenance type.");
        }

        var query = GetAccessibleWorkOrders();

        if (maintenanceType.HasValue)
        {
            query = query.Where(w =>
                w.MaintenanceType == maintenanceType.Value);
        }

        ViewData["CurrentMaintenanceType"] = maintenanceType;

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

        return View(workOrder);
    }

    // GET: WorkOrders/Create
    [Authorize(Roles = AppRoles.Administrator)]
    public async Task<IActionResult> Create()
    {
        await PopulateAssetsAsync();

        return View(new WorkOrder());
    }

    // POST: WorkOrders/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = AppRoles.Administrator)]
    public async Task<IActionResult> Create(
        [Bind("Title,Description,AssetId,DueDate,MaintenanceType")]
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

        workOrder.Title =
            workOrder.Title?.Trim() ?? string.Empty;

        workOrder.Description =
            workOrder.Description?.Trim() ?? string.Empty;

        await ValidateWorkOrderAsync(workOrder);

        if (!ModelState.IsValid)
        {
            await PopulateAssetsAsync(workOrder.AssetId);

            return View(workOrder);
        }

        workOrder.CreatedById = userId;
        workOrder.CreatedAt = DateTime.UtcNow;
        workOrder.Status = WorkOrderStatus.Open;
        workOrder.Priority = WorkOrderPriority.Medium;

        try
        {
            _context.WorkOrders.Add(workOrder);

            await _context.SaveChangesAsync();

            _logger.LogInformation(
                "Work order {WorkOrderId} created.",
                workOrder.Id);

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

        if (workOrder.Status == WorkOrderStatus.Completed ||
            workOrder.Status == WorkOrderStatus.Cancelled)
        {
            return BadRequest(
                "This work order cannot be edited.");
        }

        await PopulateAssetsAsync(workOrder.AssetId);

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

        if (workOrder.Status == WorkOrderStatus.Completed ||
            workOrder.Status == WorkOrderStatus.Cancelled)
        {
            return BadRequest(
                "This work order cannot be edited.");
        }

        await TryUpdateModelAsync(
            workOrder,
            "",
            w => w.Title,
            w => w.Description,
            w => w.AssetId,
            w => w.DueDate,
            w => w.MaintenanceType);

        // Navigation properties are not submitted
        // through the edit form.
        ModelState.Remove(nameof(WorkOrder.Asset));
        ModelState.Remove(nameof(WorkOrder.CreatedBy));

        workOrder.Title =
            workOrder.Title?.Trim() ?? string.Empty;

        workOrder.Description =
            workOrder.Description?.Trim() ?? string.Empty;

        await ValidateWorkOrderAsync(workOrder);

        if (ModelState.IsValid)
        {
            try
            {
                await _context.SaveChangesAsync();

                _logger.LogInformation(
                    "Work order {WorkOrderId} updated.",
                    workOrder.Id);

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

        return View(workOrder);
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
    }
}