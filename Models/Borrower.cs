using System.ComponentModel.DataAnnotations;

namespace InventoryMvcApp.Models;

public class Borrower
{
    public int Id { get; set; }

    [Required, StringLength(120), Display(Name = "Full name")]
    public string FullName { get; set; } = "";

    [Required, StringLength(40), Display(Name = "Campus ID number")]
    public string IdNumber { get; set; } = "";

    public List<BorrowRecord> BorrowRecords { get; set; } = [];
}
