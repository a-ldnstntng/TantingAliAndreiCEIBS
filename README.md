# Campus Equipment Inventory & Borrowing System

InventoryMvcApp is an ASP.NET Core MVC project using EF Core, SQLite, Razor, and Bootstrap 5.

## Run locally

Install the .NET 10 SDK. From the directory containing `InventoryMvcApp.csproj`, run:

```powershell
dotnet run --no-launch-profile --urls http://localhost:5174
```

Open [localhost:5174](http://localhost:5174). The app applies the checked-in EF Core migration to `App_Data/inventory.db` at startup. A new database has no categories, equipment, borrowers, or loans. SQLite keeps local changes between runs. You can point to a separate database by setting `ConnectionStrings__Inventory` to a SQLite connection string.

## Try the borrowing flow

1. Create a category and add equipment with a total quantity.
2. Register a borrower with a campus ID number.
3. Record a loan. Its quantity is deducted from available stock immediately. The form rejects requests that exceed available stock or target equipment under repair.
4. Open the borrow record and select **Return item**. The quantity is added back to available stock.

Use **Equipment** to search by item name or asset tag and narrow results by category. Editing an active loan updates its stock allocation. Deleting an active borrow record releases its stock. Delete related records before deleting a borrower or equipment item, and move or remove equipment before deleting its category.

## Migration commands

```powershell
dotnet tool restore
dotnet ef migrations list
dotnet ef database update
```
