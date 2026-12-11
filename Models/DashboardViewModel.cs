namespace InventoryMvcApp.Models;

public record DashboardViewModel(
    int EquipmentCount,
    int AvailableUnits,
    int OpenLoans,
    int BorrowerCount,
    int CategoryCount,
    IReadOnlyList<BorrowRecord> RecentLoans,
    IReadOnlyList<BorrowRecord> OldestOpenLoans);
