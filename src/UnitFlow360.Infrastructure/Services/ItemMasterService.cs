using Microsoft.EntityFrameworkCore;
using UnitFlow360.Core.Entities;
using UnitFlow360.Infrastructure.Data;

namespace UnitFlow360.Infrastructure.Services;

public sealed record ItemListRow(int Id, string Code, string Name, string CategoryName, string UnitOfMeasure, string Status, string? Description);
public sealed record CategoryOption(int Id, string Name);
public sealed record SupplierOption(int Id, string Code, string Name);
public sealed record CategoryListRow(int Id, string Name, string? Description, string Status, int ItemCount);

public sealed class ItemMasterService
{
    public IReadOnlyList<ItemListRow> GetItems(string? search = null, string status = "Active items")
    {
        using var db = DatabaseBootstrapper.CreateDbContext();
        var query = db.Items.AsNoTracking().Include(x => x.Category).AsQueryable();
        if (status == "Active items") query = query.Where(x => x.IsActive);
        else if (status == "Inactive items") query = query.Where(x => !x.IsActive);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            query = query.Where(x => x.Code.ToLower().Contains(term) || x.Name.ToLower().Contains(term));
        }
        return query.OrderBy(x => x.Code).Select(x => new ItemListRow(x.Id, x.Code, x.Name,
            x.Category!.Name, x.UnitOfMeasure, x.IsActive ? "Active" : "Inactive", x.Description)).ToList();
    }

    public IReadOnlyList<CategoryListRow> GetCategories()
    {
        using var db = DatabaseBootstrapper.CreateDbContext();
        return db.ItemCategories.AsNoTracking().OrderBy(x => x.Name)
            .Select(x => new CategoryListRow(x.Id, x.Name, x.Description,
                x.IsActive ? "Active" : "Inactive", x.Items.Count)).ToList();
    }

    public IReadOnlyList<CategoryOption> GetActiveCategories()
    {
        using var db = DatabaseBootstrapper.CreateDbContext();
        return db.ItemCategories.AsNoTracking().Where(x => x.IsActive)
            .OrderBy(x => x.Name).Select(x => new CategoryOption(x.Id, x.Name)).ToList();
    }

    public IReadOnlyList<SupplierOption> GetActiveSuppliers()
    {
        using var db = DatabaseBootstrapper.CreateDbContext();
        return db.Suppliers.AsNoTracking().Where(x => x.IsActive).OrderBy(x => x.Name)
            .Select(x => new SupplierOption(x.Id, x.Code, x.Name)).ToList();
    }

    public Item? GetItem(int id)
    {
        using var db = DatabaseBootstrapper.CreateDbContext();
        return db.Items.AsNoTracking().SingleOrDefault(x => x.Id == id);
    }

    public void SaveItem(int? id, string code, string name, int categoryId, string unit,
        string? description, decimal reorderLevel = 0, decimal targetStockLevel = 0, int? preferredSupplierId = null)
    {
        code = code.Trim().ToUpperInvariant();
        name = name.Trim();
        unit = unit.Trim();
        description = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
        if (string.IsNullOrWhiteSpace(code)) throw new InvalidOperationException("Enter an item code.");
        if (string.IsNullOrWhiteSpace(name)) throw new InvalidOperationException("Enter an item name.");
        if (code.Length > 50) throw new InvalidOperationException("Item code cannot exceed 50 characters.");
        if (name.Length > 200) throw new InvalidOperationException("Item name cannot exceed 200 characters.");
        if (string.IsNullOrWhiteSpace(unit)) throw new InvalidOperationException("Enter a unit of measure.");
        if (unit.Length > 20) throw new InvalidOperationException("Unit of measure cannot exceed 20 characters.");
        if (reorderLevel < 0 || targetStockLevel < 0)
            throw new InvalidOperationException("Stock levels cannot be negative.");
        if (targetStockLevel > 0 && targetStockLevel < reorderLevel)
            throw new InvalidOperationException("Target stock level cannot be lower than reorder level.");

        using var db = DatabaseBootstrapper.CreateDbContext();
        if (preferredSupplierId.HasValue && !db.Suppliers.Any(x => x.Id == preferredSupplierId.Value && x.IsActive))
            throw new InvalidOperationException("Select an active preferred supplier.");
        if (!db.ItemCategories.Any(x => x.Id == categoryId && x.IsActive))
            throw new InvalidOperationException("Select an active category.");
        if (db.Items.Any(x => x.Code == code && x.Id != id))
            throw new InvalidOperationException("This item code already exists. Item codes must be unique.");

        Item item;
        if (id.HasValue)
        {
            item = db.Items.SingleOrDefault(x => x.Id == id.Value)
                ?? throw new InvalidOperationException("The selected item could not be found.");
            item.UpdatedAtUtc = DateTime.UtcNow;
        }
        else
        {
            item = new Item { CreatedAtUtc = DateTime.UtcNow };
            db.Items.Add(item);
        }
        item.Code = code;
        item.Name = name;
        item.CategoryId = categoryId;
        item.UnitOfMeasure = unit;
        item.Description = description;
        item.ReorderLevel = reorderLevel;
        item.TargetStockLevel = targetStockLevel;
        item.PreferredSupplierId = preferredSupplierId;
        db.SaveChanges();
    }

    public void SetItemActive(int id, bool isActive)
    {
        using var db = DatabaseBootstrapper.CreateDbContext();
        var item = db.Items.SingleOrDefault(x => x.Id == id)
            ?? throw new InvalidOperationException("The selected item could not be found.");
        item.IsActive = isActive;
        item.UpdatedAtUtc = DateTime.UtcNow;
        db.SaveChanges();
    }

    public void SaveCategory(int? id, string name, string? description, bool isActive)
    {
        name = name.Trim();
        description = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
        if (string.IsNullOrWhiteSpace(name)) throw new InvalidOperationException("Enter a category name.");
        if (name.Length > 100) throw new InvalidOperationException("Category name cannot exceed 100 characters.");
        using var db = DatabaseBootstrapper.CreateDbContext();
        if (db.ItemCategories.Any(x => x.Name.ToLower() == name.ToLower() && x.Id != id))
            throw new InvalidOperationException("A category with this name already exists.");
        ItemCategory category;
        if (id.HasValue)
        {
            category = db.ItemCategories.SingleOrDefault(x => x.Id == id.Value)
                ?? throw new InvalidOperationException("The selected category could not be found.");
        }
        else
        {
            category = new ItemCategory { CreatedAtUtc = DateTime.UtcNow };
            db.ItemCategories.Add(category);
        }
        category.Name = name;
        category.Description = description;
        category.IsActive = isActive;
        db.SaveChanges();
    }
}