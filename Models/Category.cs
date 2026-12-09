using System.ComponentModel.DataAnnotations;

namespace InventoryMvcApp.Models;

public class Category
{
    public int Id { get; set; }

    [Required, StringLength(100), Display(Name = "Category name")]
    public string Name { get; set; } = "";

    public List<Equipment> Equipments { get; set; } = [];
}
