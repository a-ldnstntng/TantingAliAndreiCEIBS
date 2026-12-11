using System.Diagnostics;
using InventoryMvcApp.Data;
using InventoryMvcApp.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace InventoryMvcApp.Controllers;

public class HomeController(InventoryDbContext db) : Controller
{
    public async Task<IActionResult> Index()
    {
        var equipmentCount = await db.Equipments.CountAsync();
        var availableUnits = await db.Equipments.Where(item => item.IsOperational)
            .SumAsync(item => item.AvailableStock);
        var openLoans = await db.BorrowRecords.CountAsync(loan => !loan.IsReturned);
        var borrowerCount = await db.Borrowers.CountAsync();
        var categoryCount = await db.Categories.CountAsync();
        var loans = db.BorrowRecords.AsNoTracking()
            .Include(loan => loan.Equipment).Include(loan => loan.Borrower);
        var recentLoans = await loans
            .OrderByDescending(loan => loan.BorrowDate).ThenByDescending(loan => loan.Id)
            .Take(5).ToListAsync();
        var oldestOpenLoans = await loans.Where(loan => !loan.IsReturned)
            .OrderBy(loan => loan.BorrowDate).ThenBy(loan => loan.Id)
            .Take(3).ToListAsync();

        return View(new DashboardViewModel(equipmentCount, availableUnits, openLoans,
            borrowerCount, categoryCount, recentLoans, oldestOpenLoans));
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error() =>
        View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
}
