using System.ComponentModel.DataAnnotations;

namespace InventoryMvcApp.Models;

public class Equipment
{
    public int Id { get; set; }

    [Required, StringLength(20), Display(Name = "Asset tag")]
    public string AssetTag { get; set; } = "";

    [Required, StringLength(100), Display(Name = "Item name")]
    public string ItemName { get; set; } = "";

    [Required, StringLength(60)]
    public string Brand { get; set; } = "";

    [Range(1, int.MaxValue, ErrorMessage = "Choose a category."), Display(Name = "Category")]
    public int CategoryId { get; set; }

    [Range(0, 500000), Display(Name = "Unit cost (PHP)")]
    public decimal UnitCost { get; set; }

    [Range(1, 500), Display(Name = "Total quantity")]
    public int TotalQuantity { get; set; } = 1;

    [Range(0, 500), Display(Name = "Available stock")]
    public int AvailableStock { get; set; }

    [DataType(DataType.Date), Display(Name = "Date acquired")]
    public DateTime DateAcquired { get; set; }

    [Display(Name = "Operational")]
    public bool IsOperational { get; set; } = true;

    public Category? Category { get; set; }
    public List<BorrowRecord> BorrowRecords { get; set; } = [];
}
