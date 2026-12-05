using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using UnitFlow360.Core.Entities;
using UnitFlow360.Infrastructure.Data;
using Xunit;

namespace UnitFlow360.Tests;

public sealed class ItemMasterPersistenceTests
{
    [Fact]
    public async Task Item_can_be_saved_with_category()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<UnitFlow360DbContext>()
            .UseSqlite(connection)
            .Options;

        await using var db = new UnitFlow360DbContext(options);
        await db.Database.EnsureCreatedAsync();

        var category = new ItemCategory { Name = "Raw Material" };
        db.ItemCategories.Add(category);
        await db.SaveChangesAsync();

        db.Items.Add(new Item
        {
            Code = "RM-001",
            Name = "Sample Material",
            CategoryId = category.Id,
            UnitOfMeasure = "Kg"
        });
        await db.SaveChangesAsync();

        var saved = await db.Items.Include(x => x.Category).SingleAsync();
        Assert.Equal("RM-001", saved.Code);
        Assert.Equal("Raw Material", saved.Category!.Name);
    }

    [Fact]
    public async Task Item_code_must_be_unique()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<UnitFlow360DbContext>()
            .UseSqlite(connection)
            .Options;

        await using var db = new UnitFlow360DbContext(options);
        await db.Database.EnsureCreatedAsync();
        var category = new ItemCategory { Name = "Components" };
        db.ItemCategories.Add(category);
        await db.SaveChangesAsync();

        db.Items.Add(new Item { Code = "CMP-001", Name = "First", CategoryId = category.Id });
        await db.SaveChangesAsync();

        db.Items.Add(new Item { Code = "CMP-001", Name = "Duplicate", CategoryId = category.Id });
        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
    }

    [Fact]
    public async Task Category_with_items_cannot_be_deleted()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<UnitFlow360DbContext>()
            .UseSqlite(connection)
            .Options;

        int categoryId;
        await using (var setupDb = new UnitFlow360DbContext(options))
        {
            await setupDb.Database.EnsureCreatedAsync();
            var category = new ItemCategory { Name = "Finished Goods" };
            setupDb.ItemCategories.Add(category);
            await setupDb.SaveChangesAsync();
            categoryId = category.Id;
            setupDb.Items.Add(new Item { Code = "FG-001", Name = "Finished Item", CategoryId = categoryId });
            await setupDb.SaveChangesAsync();
        }

        // Use a fresh context so the dependent item is not tracked; this verifies
        // SQLite's actual RESTRICT foreign-key behavior rather than change tracking.
        await using var deleteDb = new UnitFlow360DbContext(options);
        var categoryToDelete = await deleteDb.ItemCategories.SingleAsync(x => x.Id == categoryId);
        deleteDb.ItemCategories.Remove(categoryToDelete);
        await Assert.ThrowsAsync<DbUpdateException>(() => deleteDb.SaveChangesAsync());
    }
}
