using InventoryMvcApp.Models;
using Microsoft.EntityFrameworkCore;

namespace InventoryMvcApp.Data;

public class InventoryDbContext(DbContextOptions<InventoryDbContext> options) : DbContext(options)
{
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Equipment> Equipments => Set<Equipment>();
    public DbSet<Borrower> Borrowers => Set<Borrower>();
    public DbSet<BorrowRecord> BorrowRecords => Set<BorrowRecord>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Equipment>(equipment =>
        {
            equipment.Property(item => item.AssetTag).UseCollation("NOCASE");
            equipment.HasIndex(item => item.AssetTag).IsUnique();
            equipment.Property(item => item.UnitCost).HasPrecision(8, 2);
            equipment.HasOne(item => item.Category).WithMany(category => category.Equipments)
                .HasForeignKey(item => item.CategoryId).OnDelete(DeleteBehavior.Restrict);
            equipment.ToTable(table => table.HasCheckConstraint("CK_Equipment_Stock",
                "TotalQuantity BETWEEN 1 AND 500 AND AvailableStock BETWEEN 0 AND TotalQuantity"));
        });

        modelBuilder.Entity<BorrowRecord>(loan =>
        {
            loan.HasOne(record => record.Borrower).WithMany(borrower => borrower.BorrowRecords)
                .HasForeignKey(record => record.BorrowerId).OnDelete(DeleteBehavior.Restrict);
            loan.HasOne(record => record.Equipment).WithMany(item => item.BorrowRecords)
                .HasForeignKey(record => record.EquipmentId).OnDelete(DeleteBehavior.Restrict);
            loan.ToTable(table => table.HasCheckConstraint("CK_BorrowRecord_Quantity",
                "Quantity BETWEEN 1 AND 500"));
        });
    }
}
