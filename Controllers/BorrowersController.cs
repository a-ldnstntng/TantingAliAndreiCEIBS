using InventoryMvcApp.Data;
using InventoryMvcApp.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace InventoryMvcApp.Controllers;

public class BorrowersController(InventoryDbContext db) : Controller
{
    private const string FormFields = "FullName,IdNumber";

    public async Task<IActionResult> Index(string? search)
    {
        var query = db.Borrowers.AsNoTracking().AsQueryable();
        search = search?.Trim();
        if (!string.IsNullOrEmpty(search))
        {
            query = query.Where(borrower => borrower.FullName.ToLower().Contains(search.ToLower()) ||
                borrower.IdNumber.ToLower().Contains(search.ToLower()));
        }

        ViewData["Search"] = search;
        return View(await query.OrderBy(borrower => borrower.FullName).ThenBy(borrower => borrower.Id).ToListAsync());
    }

    public async Task<IActionResult> Details(int id)
    {
        var borrower = await db.Borrowers.AsNoTracking().Include(borrower => borrower.BorrowRecords)
            .SingleOrDefaultAsync(borrower => borrower.Id == id);
        return borrower is null ? NotFound() : View(borrower);
    }

    public IActionResult Create() => View("Form", new Borrower());

    [HttpPost]
    public async Task<IActionResult> Create([Bind(FormFields)] Borrower input)
    {
        if (!ModelState.IsValid) return View("Form", input);

        input.FullName = input.FullName.Trim();
        input.IdNumber = input.IdNumber.Trim();
        db.Borrowers.Add(input);
        await db.SaveChangesAsync();

        TempData["Message"] = "Borrower added.";
        return RedirectToAction(nameof(Details), new { id = input.Id });
    }

    public async Task<IActionResult> Edit(int id)
    {
        var borrower = await db.Borrowers.FindAsync(id);
        return borrower is null ? NotFound() : View("Form", borrower);
    }

    [HttpPost]
    public async Task<IActionResult> Edit(int id, [Bind(FormFields)] Borrower input)
    {
        var borrower = await db.Borrowers.FindAsync(id);
        if (borrower is null) return NotFound();

        input.Id = id;
        if (!ModelState.IsValid) return View("Form", input);

        borrower.FullName = input.FullName.Trim();
        borrower.IdNumber = input.IdNumber.Trim();
        await db.SaveChangesAsync();

        TempData["Message"] = "Borrower updated.";
        return RedirectToAction(nameof(Details), new { id });
    }

    public async Task<IActionResult> Delete(int id)
    {
        var borrower = await db.Borrowers.FindAsync(id);
        return borrower is null ? NotFound() : View(borrower);
    }

    [HttpPost, ActionName(nameof(Delete))]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        await using var transaction = await db.Database.BeginTransactionAsync();
        var borrower = await db.Borrowers.FindAsync(id);
        if (borrower is null) return NotFound();

        if (await db.BorrowRecords.AnyAsync(record => record.BorrowerId == id))
        {
            ModelState.AddModelError("", "Remove this borrower’s borrow records before deleting the borrower.");
            return View("Delete", borrower);
        }

        db.Borrowers.Remove(borrower);
        await db.SaveChangesAsync();
        await transaction.CommitAsync();

        TempData["Message"] = "Borrower deleted.";
        return RedirectToAction(nameof(Index));
    }
}
