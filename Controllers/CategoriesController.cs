using InventoryMvcApp.Data;
using InventoryMvcApp.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace InventoryMvcApp.Controllers;

public class CategoriesController(InventoryDbContext db) : Controller
{
    private const string FormFields = "Name";

    public async Task<IActionResult> Index(string? search)
    {
        var query = db.Categories.AsNoTracking().AsQueryable();
        search = search?.Trim();
        if (!string.IsNullOrEmpty(search))
        {
            query = query.Where(category => category.Name.ToLower().Contains(search.ToLower()));
        }

        ViewData["Search"] = search;
        return View(await query.OrderBy(category => category.Name).ThenBy(category => category.Id).ToListAsync());
    }

    public async Task<IActionResult> Details(int id)
    {
        var category = await db.Categories.AsNoTracking().Include(category => category.Equipments)
            .SingleOrDefaultAsync(category => category.Id == id);
        return category is null ? NotFound() : View(category);
    }

    public IActionResult Create() => View("Form", new Category());

    [HttpPost]
    public async Task<IActionResult> Create([Bind(FormFields)] Category input)
    {
        if (!ModelState.IsValid) return View("Form", input);

        input.Name = input.Name.Trim();
        db.Categories.Add(input);
        await db.SaveChangesAsync();

        TempData["Message"] = "Category added.";
        return RedirectToAction(nameof(Details), new { id = input.Id });
    }

    public async Task<IActionResult> Edit(int id)
    {
        var category = await db.Categories.FindAsync(id);
        return category is null ? NotFound() : View("Form", category);
    }

    [HttpPost]
    public async Task<IActionResult> Edit(int id, [Bind(FormFields)] Category input)
    {
        var category = await db.Categories.FindAsync(id);
        if (category is null) return NotFound();

        input.Id = id;
        if (!ModelState.IsValid) return View("Form", input);

        category.Name = input.Name.Trim();
        await db.SaveChangesAsync();

        TempData["Message"] = "Category updated.";
        return RedirectToAction(nameof(Details), new { id });
    }

    public async Task<IActionResult> Delete(int id)
    {
        var category = await db.Categories.FindAsync(id);
        return category is null ? NotFound() : View(category);
    }

    [HttpPost, ActionName(nameof(Delete))]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        await using var transaction = await db.Database.BeginTransactionAsync();
        var category = await db.Categories.FindAsync(id);
        if (category is null) return NotFound();

        if (await db.Equipments.AnyAsync(record => record.CategoryId == id))
        {
            ModelState.AddModelError("", "Move or delete the equipment in this category before deleting it.");
            return View("Delete", category);
        }

        db.Categories.Remove(category);
        await db.SaveChangesAsync();
        await transaction.CommitAsync();

        TempData["Message"] = "Category deleted.";
        return RedirectToAction(nameof(Index));
    }
}
