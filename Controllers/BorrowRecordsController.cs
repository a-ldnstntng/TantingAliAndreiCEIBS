using InventoryMvcApp.Data;
using InventoryMvcApp.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace InventoryMvcApp.Controllers;

public class BorrowRecordsController(InventoryDbContext db) : Controller
{
    private const string FormFields = "BorrowerId,EquipmentId,Quantity,BorrowDate";

    public async Task<IActionResult> Index(string? search, string? status)
    {
        var query = ReadLoans();
        search = search?.Trim().ToLower();
        if (!string.IsNullOrEmpty(search))
        {
            query = query.Where(loan => loan.Borrower!.FullName.ToLower().Contains(search) ||
                loan.Equipment!.ItemName.ToLower().Contains(search) ||
                loan.Equipment.AssetTag.ToLower().Contains(search));
        }

        query = status switch
        {
            "open" => query.Where(loan => !loan.IsReturned),
            "returned" => query.Where(loan => loan.IsReturned),
            _ => query
        };

        ViewData["Search"] = search;
        ViewData["Status"] = status;
        return View(await query.OrderByDescending(loan => loan.BorrowDate)
            .ThenByDescending(loan => loan.Id).ToListAsync());
    }

    public async Task<IActionResult> Details(int id)
    {
        var loan = await ReadLoans().SingleOrDefaultAsync(loan => loan.Id == id);
        return loan is null ? NotFound() : View(loan);
    }

    public async Task<IActionResult> Create(int? equipmentId)
    {
        var input = new BorrowRecord { BorrowDate = DateTime.Today, EquipmentId = equipmentId ?? 0 };
        return await LoanForm(input);
    }

    [HttpPost]
    public async Task<IActionResult> Create([Bind(FormFields)] BorrowRecord input)
    {
        await using var transaction = await db.Database.BeginTransactionAsync();
        var equipment = await ValidateLoan(input);
        if (equipment is null) return await LoanForm(input);

        if (!CanAllocate(equipment, input.Quantity)) return await LoanForm(input);

        equipment.AvailableStock -= input.Quantity;
        db.BorrowRecords.Add(input);
        await db.SaveChangesAsync();
        await transaction.CommitAsync();

        TempData["Message"] = "Loan recorded. Available stock was updated.";
        return RedirectToAction(nameof(Details), new { id = input.Id });
    }

    public async Task<IActionResult> Edit(int id)
    {
        var loan = await db.BorrowRecords.AsNoTracking().SingleOrDefaultAsync(loan => loan.Id == id);
        return loan is null ? NotFound() : await LoanForm(loan);
    }

    [HttpPost]
    public async Task<IActionResult> Edit(int id, [Bind(FormFields)] BorrowRecord input)
    {
        await using var transaction = await db.Database.BeginTransactionAsync();
        var loan = await db.BorrowRecords.Include(loan => loan.Equipment)
            .SingleOrDefaultAsync(loan => loan.Id == id);
        if (loan is null) return NotFound();

        input.Id = id;
        input.IsReturned = loan.IsReturned;
        var equipment = await ValidateLoan(input);
        if (equipment is null) return await LoanForm(input);

        if (!loan.IsReturned)
        {
            var sameEquipment = loan.EquipmentId == equipment.Id;
            var additionalUnits = sameEquipment ? input.Quantity - loan.Quantity : input.Quantity;
            if (additionalUnits > 0 && !CanAllocate(equipment, additionalUnits))
            {
                return await LoanForm(input);
            }

            loan.Equipment!.AvailableStock += loan.Quantity;
            equipment.AvailableStock -= input.Quantity;
        }

        loan.BorrowerId = input.BorrowerId;
        loan.EquipmentId = input.EquipmentId;
        loan.Quantity = input.Quantity;
        loan.BorrowDate = input.BorrowDate;
        await db.SaveChangesAsync();
        await transaction.CommitAsync();

        TempData["Message"] = "Borrow record updated.";
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    public async Task<IActionResult> Return(int id)
    {
        await using var transaction = await db.Database.BeginTransactionAsync();
        var loan = await db.BorrowRecords.Include(loan => loan.Equipment)
            .SingleOrDefaultAsync(loan => loan.Id == id);
        if (loan is null) return NotFound();

        if (!loan.IsReturned)
        {
            loan.Equipment!.AvailableStock += loan.Quantity;
            loan.IsReturned = true;
            await db.SaveChangesAsync();
            await transaction.CommitAsync();
            TempData["Message"] = "Item returned. Stock restored.";
        }
        else
        {
            TempData["Message"] = "This loan was already returned.";
        }

        return RedirectToAction(nameof(Details), new { id });
    }

    public async Task<IActionResult> Delete(int id)
    {
        var loan = await ReadLoans().SingleOrDefaultAsync(loan => loan.Id == id);
        return loan is null ? NotFound() : View(loan);
    }

    [HttpPost, ActionName(nameof(Delete))]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        await using var transaction = await db.Database.BeginTransactionAsync();
        var loan = await db.BorrowRecords.Include(loan => loan.Equipment)
            .SingleOrDefaultAsync(loan => loan.Id == id);
        if (loan is null) return NotFound();

        if (!loan.IsReturned)
        {
            loan.Equipment!.AvailableStock += loan.Quantity;
        }

        db.BorrowRecords.Remove(loan);
        await db.SaveChangesAsync();
        await transaction.CommitAsync();

        TempData["Message"] = "Borrow record deleted.";
        return RedirectToAction(nameof(Index));
    }

    private IQueryable<BorrowRecord> ReadLoans() => db.BorrowRecords.AsNoTracking()
        .Include(loan => loan.Borrower).Include(loan => loan.Equipment);

    private async Task<Equipment?> ValidateLoan(BorrowRecord loan)
    {
        if (!ModelState.IsValid) return null;

        if (!await db.Borrowers.AnyAsync(borrower => borrower.Id == loan.BorrowerId))
        {
            ModelState.AddModelError(nameof(BorrowRecord.BorrowerId), "Choose an existing borrower.");
        }

        var equipment = await db.Equipments.FindAsync(loan.EquipmentId);
        if (equipment is null)
        {
            ModelState.AddModelError(nameof(BorrowRecord.EquipmentId), "Choose an existing equipment item.");
        }

        if (loan.BorrowDate == default)
        {
            ModelState.AddModelError(nameof(BorrowRecord.BorrowDate), "Enter the borrow date.");
        }

        return ModelState.IsValid ? equipment : null;
    }

    private bool CanAllocate(Equipment equipment, int quantity)
    {
        if (!equipment.IsOperational)
        {
            ModelState.AddModelError(nameof(BorrowRecord.EquipmentId), "This equipment is under repair.");
            return false;
        }

        if (quantity > equipment.AvailableStock)
        {
            ModelState.AddModelError(nameof(BorrowRecord.Quantity),
                $"Insufficient stock. Only {equipment.AvailableStock} units are available.");
            return false;
        }

        return true;
    }

    private async Task<IActionResult> LoanForm(BorrowRecord loan)
    {
        var borrowers = await db.Borrowers.AsNoTracking().OrderBy(borrower => borrower.FullName)
            .Select(borrower => new { borrower.Id, Label = borrower.FullName + " (" + borrower.IdNumber + ")" })
            .ToListAsync();
        var equipment = await db.Equipments.AsNoTracking().OrderBy(item => item.ItemName).ToListAsync();
        var choices = equipment.Select(item => new
        {
            item.Id,
            Label = $"{item.ItemName} ({item.AssetTag}) · " +
                (item.IsOperational ? $"{item.AvailableStock} available" : "Under repair")
        });

        ViewBag.Borrowers = new SelectList(borrowers, "Id", "Label", loan.BorrowerId);
        ViewBag.Equipment = new SelectList(choices, "Id", "Label", loan.EquipmentId);
        ViewBag.HasBorrowers = borrowers.Count > 0;
        ViewBag.HasEquipment = equipment.Count > 0;
        return View("Form", loan);
    }
}
