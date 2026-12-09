using System.ComponentModel.DataAnnotations;

namespace InventoryMvcApp.Models;

public class BorrowRecord
{
    public int Id { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Choose a borrower."), Display(Name = "Borrower")]
    public int BorrowerId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Choose equipment."), Display(Name = "Equipment")]
    public int EquipmentId { get; set; }

    [Range(1, 500)]
    public int Quantity { get; set; } = 1;

    [DataType(DataType.Date), Display(Name = "Borrow date")]
    public DateTime BorrowDate { get; set; }

    public bool IsReturned { get; set; }

    public Borrower? Borrower { get; set; }
    public Equipment? Equipment { get; set; }
}
