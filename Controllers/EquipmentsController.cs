using InventoryMvcApp.Data;
using InventoryMvcApp.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace InventoryMvcApp.Controllers;

public class EquipmentsController(InventoryDbContext db) : Controller
{
    private const string FormFields = "AssetTag,ItemName,Brand,CategoryId,UnitCost,TotalQuantity,DateAcquired,IsOperational";

    public async Task<IActionResult> Index(string? search, int? categoryId)
    {
        var query = db.Equipments.AsNoTracking().Include(item => item.Category).AsQueryable();
        search = search?.Trim();
        if (!string.IsNullOrEmpty(search))
        {
            var escaped = search.Replace("!", "!!").Replace("%", "!%").Replace("_", "!_");
            var pattern = $"%{escaped}%";
            query = query.Where(item => EF.Functions.Like(item.ItemName, pattern, "!") ||
                EF.Functions.Like(item.AssetTag, pattern, "!"));
        }

        if (categoryId.HasValue)
        {
            query = query.Where(item => item.CategoryId == categoryId);
        }

        ViewData["Search"] = search;
        await LoadCategories(categoryId);
        return View(await query.OrderBy(item => item.ItemName).ThenBy(item => item.AssetTag).ToListAsync());
    }

    public async Task<IActionResult> Details(int id)
    {
        var item = await ReadItem(id);
        return item is null ? NotFound() : View(item);
    }

    public async Task<IActionResult> Create()
    {
        await LoadCategories();
        return View("Form", new Equipment { DateAcquired = DateTime.Today });
    }

    [HttpPost]
    public async Task<IActionResult> Create([Bind(FormFields)] Equipment input)
    {
        await using var transaction = await db.Database.BeginTransactionAsync();
        if (!await ValidateItem(input))
        {
            await LoadCategories(input.CategoryId);
            return View("Form", input);
        }

        input.AvailableStock = input.TotalQuantity;
        db.Equipments.Add(input);
        await db.SaveChangesAsync();
        await transaction.CommitAsync();

        TempData["Message"] = "Equipment added.";
        return RedirectToAction(nameof(Details), new { id = input.Id });
    }

    public async Task<IActionResult> Edit(int id)
    {
        var item = await ReadItem(id);
        if (item is null) return NotFound();

        await LoadCategories(item.CategoryId);
        return View("Form", item);
    }

    [HttpPost]
    public async Task<IActionResult> Edit(int id, [Bind(FormFields)] Equipment input)
    {
        await using var transaction = await db.Database.BeginTransactionAsync();
        var item = await db.Equipments.FindAsync(id);
        if (item is null) return NotFound();

        input.Id = id;
        var checkedOut = item.TotalQuantity - item.AvailableStock;
        if (input.TotalQuantity < checkedOut)
        {
            ModelState.AddModelError(nameof(Equipment.TotalQuantity),
                $"At least {checkedOut} units are required while those units are checked out.");
        }

        if (!await ValidateItem(input))
        {
            await LoadCategories(input.CategoryId);
            return View("Form", input);
        }

        input.AvailableStock = input.TotalQuantity - checkedOut;
        db.Entry(item).CurrentValues.SetValues(input);
        await db.SaveChangesAsync();
        await transaction.CommitAsync();

        TempData["Message"] = "Equipment updated.";
        return RedirectToAction(nameof(Details), new { id });
    }

    public async Task<IActionResult> Delete(int id)
    {
        var item = await ReadItem(id);
        return item is null ? NotFound() : View(item);
    }

    [HttpPost, ActionName(nameof(Delete))]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        await using var transaction = await db.Database.BeginTransactionAsync();
        var item = await db.Equipments.Include(item => item.Category).SingleOrDefaultAsync(item => item.Id == id);
        if (item is null) return NotFound();

        if (await db.BorrowRecords.AnyAsync(loan => loan.EquipmentId == id))
        {
            ModelState.AddModelError("", "Remove the borrow records for this item before deleting it.");
            return View("Delete", item);
        }

        db.Equipments.Remove(item);
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        TempData["Message"] = "Equipment deleted.";
        return RedirectToAction(nameof(Index));
    }

    private Task<Equipment?> ReadItem(int id) => db.Equipments.AsNoTracking().Include(item => item.Category)
        .SingleOrDefaultAsync(item => item.Id == id);

    private async Task LoadCategories(int? selected = null)
    {
        var categories = await db.Categories.AsNoTracking().OrderBy(category => category.Name).ToListAsync();
        ViewBag.Categories = new SelectList(categories, nameof(Category.Id), nameof(Category.Name), selected);
    }

    private async Task<bool> ValidateItem(Equipment item)
    {
        if (!ModelState.IsValid) return false;

        item.AssetTag = item.AssetTag.Trim();
        item.ItemName = item.ItemName.Trim();
        item.Brand = item.Brand.Trim();

        if (!await db.Categories.AnyAsync(category => category.Id == item.CategoryId))
        {
            ModelState.AddModelError(nameof(Equipment.CategoryId), "Choose an existing category.");
        }

        if (await db.Equipments.AnyAsync(other => other.Id != item.Id && other.AssetTag == item.AssetTag))
        {
            ModelState.AddModelError(nameof(Equipment.AssetTag), "This asset tag is already in use.");
        }

        if (item.DateAcquired == default)
        {
            ModelState.AddModelError(nameof(Equipment.DateAcquired), "Enter the date acquired.");
        }

        if (decimal.Round(item.UnitCost, 2) != item.UnitCost)
        {
            ModelState.AddModelError(nameof(Equipment.UnitCost), "Enter a cost with at most two decimal places.");
        }

        return ModelState.IsValid;
    }
}
