using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MaintenanceManagement.Web.Models;
using MaintenanceManagement.Web.Data;

namespace MaintenanceManagement.Web.Controllers;

[Authorize(Roles = AppRoles.Administrator + "," + AppRoles.Technician)]
public class AssetsController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly ILogger<AssetsController> _logger;

    public AssetsController(
        ApplicationDbContext context,
        ILogger<AssetsController> logger)
    {
        _context = context;
        _logger = logger;
    }

    // GET: Assets
    public async Task<IActionResult> Index(
        string? searchString,
        AssetStatus? status)
    {
        if (!ModelState.IsValid ||
            (status.HasValue && !Enum.IsDefined(status.Value)))
        {
            return BadRequest("Invalid search or status filter.");
        }

        var assets = _context.Assets
            .AsNoTracking()
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(searchString))
        {
            searchString = searchString.Trim();

            var searchTerm = searchString.ToLowerInvariant();

            assets = assets.Where(a =>
                a.Name.ToLower().Contains(searchTerm) ||
                a.AssetNumber.ToLower().Contains(searchTerm) ||
                a.Category.ToLower().Contains(searchTerm) ||
                a.Location.ToLower().Contains(searchTerm));
        }

        if (status.HasValue)
        {
            assets = assets.Where(a => a.Status == status.Value);
        }

        ViewData["CurrentFilter"] = searchString;
        ViewData["CurrentStatus"] = status;

        return View(await assets
            .OrderBy(a => a.Name)
            .ToListAsync());
    }

    // GET: Assets/Details/5
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var asset = await _context.Assets
            .AsNoTracking()
            .FirstOrDefaultAsync(a => a.Id == id);

        if (asset == null)
        {
            return NotFound();
        }

        return View(asset);
    }

    // GET: Assets/Create
    [Authorize(Roles = AppRoles.Administrator)]
    public IActionResult Create()
    {
        return View(new Asset());
    }

    // POST: Assets/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = AppRoles.Administrator)]
    public async Task<IActionResult> Create(
        [Bind("Name,AssetNumber,Category,Location,Manufacturer,SerialNumber,Description,InstallationDate,Status")]
        Asset asset)
    {
        if (!ModelState.IsValid)
        {
            return View(asset);
        }

        NormalizeAsset(asset);

        if (!await ValidateAssetAsync(asset))
        {
            return View(asset);
        }

        asset.CreatedAt = DateTime.UtcNow;

        try
        {
            _context.Assets.Add(asset);
            await _context.SaveChangesAsync();

            _logger.LogInformation(
                "Asset {AssetNumber} created successfully.",
                asset.AssetNumber);

            TempData["SuccessMessage"] =
                "Asset created successfully.";

            return RedirectToAction(nameof(Index));
        }
        catch (DbUpdateException ex)
        {
            _logger.LogError(ex, "Failed to create asset.");

            ModelState.AddModelError(
                string.Empty,
                "Unable to save the asset. Please try again.");
        }

        return View(asset);
    }

    // GET: Assets/Edit/5
    [Authorize(Roles = AppRoles.Administrator)]
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var asset = await _context.Assets.FindAsync(id);

        if (asset == null)
        {
            return NotFound();
        }

        return View(asset);
    }

    // POST: Assets/Edit/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = AppRoles.Administrator)]
    public async Task<IActionResult> Edit(int id)
    {
        var asset = await _context.Assets.FindAsync(id);

        if (asset == null)
        {
            return NotFound();
        }

        if (!await TryUpdateModelAsync(
            asset,
            "",
            a => a.Name,
            a => a.AssetNumber,
            a => a.Category,
            a => a.Location,
            a => a.Manufacturer,
            a => a.SerialNumber,
            a => a.Description,
            a => a.InstallationDate,
            a => a.Status))
        {
            return View(asset);
        }

        NormalizeAsset(asset);

        if (!await ValidateAssetAsync(asset, id))
        {
            return View(asset);
        }

        try
        {
            await _context.SaveChangesAsync();

            _logger.LogInformation(
                "Asset {AssetId} updated successfully.",
                id);

            TempData["SuccessMessage"] =
                "Asset updated successfully.";

            return RedirectToAction(nameof(Index));
        }
        catch (DbUpdateConcurrencyException)
        {
            if (!await _context.Assets.AnyAsync(a => a.Id == id))
            {
                return NotFound();
            }

            ModelState.AddModelError(
                string.Empty,
                "The asset could not be updated. Please reload and try again.");
        }
        catch (DbUpdateException ex)
        {
            _logger.LogError(
                ex,
                "Failed to update asset {AssetId}.",
                id);

            ModelState.AddModelError(
                string.Empty,
                "Unable to update the asset. Please try again.");
        }

        return View(asset);
    }

    // GET: Assets/Delete/5
    [Authorize(Roles = AppRoles.Administrator)]
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var asset = await _context.Assets
            .AsNoTracking()
            .FirstOrDefaultAsync(a => a.Id == id);

        if (asset == null)
        {
            return NotFound();
        }

        return View(asset);
    }

    // POST: Assets/Delete/5
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = AppRoles.Administrator)]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var asset = await _context.Assets.FindAsync(id);

        if (asset == null)
        {
            return NotFound();
        }

        try
        {
            _context.Assets.Remove(asset);
            await _context.SaveChangesAsync();

            _logger.LogInformation(
                "Asset {AssetId} deleted successfully.",
                id);

            TempData["SuccessMessage"] =
                "Asset deleted successfully.";

            return RedirectToAction(nameof(Index));
        }
        catch (DbUpdateException ex)
        {
            _logger.LogError(
                ex,
                "Failed to delete asset {AssetId}.",
                id);

            ModelState.AddModelError(
                string.Empty,
                "Unable to delete the asset.");

            return View("Delete", asset);
        }
    }

    // Normalize user input
    private static void NormalizeAsset(Asset asset)
    {
        asset.Name = asset.Name?.Trim() ?? string.Empty;

        asset.AssetNumber = asset.AssetNumber?
            .Trim()
            .ToUpperInvariant() ?? string.Empty;

        asset.Category = asset.Category?.Trim() ?? string.Empty;

        asset.Location = asset.Location?.Trim() ?? string.Empty;

        asset.Manufacturer = NormalizeOptionalText(
            asset.Manufacturer);

        asset.SerialNumber = NormalizeOptionalText(
            asset.SerialNumber);

        asset.Description = NormalizeOptionalText(
            asset.Description);
    }

    // Convert empty optional fields to null
    private static string? NormalizeOptionalText(string? value)
    {
        return string.IsNullOrWhiteSpace(value)
            ? null
            : value.Trim();
    }

    // Shared server-side validation
    private async Task<bool> ValidateAssetAsync(
        Asset asset,
        int? existingAssetId = null)
    {
        if (string.IsNullOrWhiteSpace(asset.Name))
        {
            ModelState.AddModelError(
                nameof(Asset.Name),
                "Asset name is required.");
        }

        if (string.IsNullOrWhiteSpace(asset.AssetNumber))
        {
            ModelState.AddModelError(
                nameof(Asset.AssetNumber),
                "Asset number is required.");
        }

        if (string.IsNullOrWhiteSpace(asset.Category))
        {
            ModelState.AddModelError(
                nameof(Asset.Category),
                "Category is required.");
        }

        if (string.IsNullOrWhiteSpace(asset.Location))
        {
            ModelState.AddModelError(
                nameof(Asset.Location),
                "Location is required.");
        }

        if (!Enum.IsDefined(asset.Status))
        {
            ModelState.AddModelError(
                nameof(Asset.Status),
                "Invalid asset status.");
        }

        if (asset.InstallationDate.HasValue &&
            asset.InstallationDate.Value.Date > DateTime.UtcNow.Date)
        {
            ModelState.AddModelError(
                nameof(Asset.InstallationDate),
                "Installation date cannot be in the future.");
        }

        if (!ModelState.IsValid)
        {
            return false;
        }

        var duplicateExists = await _context.Assets.AnyAsync(a =>
            a.AssetNumber == asset.AssetNumber &&
            (!existingAssetId.HasValue ||
             a.Id != existingAssetId.Value));

        if (duplicateExists)
        {
            ModelState.AddModelError(
                nameof(Asset.AssetNumber),
                "An asset with this asset number already exists.");
        }

        return ModelState.IsValid;
    }
}