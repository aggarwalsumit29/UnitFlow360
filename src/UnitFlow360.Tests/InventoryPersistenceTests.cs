using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using UnitFlow360.Core.Entities;
using UnitFlow360.Infrastructure.Data;
using Xunit;

namespace UnitFlow360.Tests;

public sealed class InventoryPersistenceTests
{
    [Fact]
    public async Task Stock_movements_persist_with_item_snapshots_and_ledger_lines()
    {
        var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await using var keepAlive = connection;
        var options = new DbContextOptionsBuilder<UnitFlow360DbContext>().UseSqlite(connection).Options;

        int itemId;
        await using (var db = new UnitFlow360DbContext(options))
        {
            await db.Database.MigrateAsync();
            var category = new ItemCategory { Name = "Raw Material" };
            db.ItemCategories.Add(category);
            await db.SaveChangesAsync();
            var item = new Item { Code = "RM001", Name = "Steel Rod", CategoryId = category.Id, UnitOfMeasure = "Kg" };
            db.Items.Add(item);
            await db.SaveChangesAsync();
            itemId = item.Id;

            db.StockMovements.Add(new StockMovement
            {
                DocumentNumber = "ST-2026-000001", MovementType = "Opening",
                MovementDate = new DateTime(2026, 12, 6),
                Lines = { new StockMovementLine
                {
                    ItemId = item.Id, ItemCodeSnapshot = item.Code,
                    ItemNameSnapshot = item.Name, UnitOfMeasureSnapshot = item.UnitOfMeasure,
                    Quantity = 25.5m
                }}
            });
            await db.SaveChangesAsync();
            item.Name = "Renamed Steel Rod";
            await db.SaveChangesAsync();
        }

        await using var verify = new UnitFlow360DbContext(options);
        var movement = await verify.StockMovements.Include(x => x.Lines).SingleAsync();
        Assert.Equal("Opening", movement.MovementType);
        Assert.Equal("Steel Rod", movement.Lines.Single().ItemNameSnapshot);
        Assert.Equal(25.5m, movement.Lines.Single().Quantity);
        Assert.Equal(itemId, movement.Lines.Single().ItemId);
    }

    [Fact]
    public async Task Stock_movement_restricts_deleting_referenced_item()
    {
        var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await using var keepAlive = connection;
        var options = new DbContextOptionsBuilder<UnitFlow360DbContext>().UseSqlite(connection).Options;

        int itemId;
        await using (var db = new UnitFlow360DbContext(options))
        {
            await db.Database.MigrateAsync();
            var category = new ItemCategory { Name = "Components" };
            db.ItemCategories.Add(category);
            await db.SaveChangesAsync();
            var item = new Item { Code = "CMP001", Name = "Fan", CategoryId = category.Id };
            db.Items.Add(item);
            await db.SaveChangesAsync();
            itemId = item.Id;
            db.StockMovements.Add(new StockMovement
            {
                DocumentNumber = "ST-2026-000002", MovementType = "Receipt",
                Lines = { new StockMovementLine
                {
                    ItemId = item.Id, ItemCodeSnapshot = item.Code,
                    ItemNameSnapshot = item.Name, UnitOfMeasureSnapshot = item.UnitOfMeasure,
                    Quantity = 3m
                }}
            });
            await db.SaveChangesAsync();
        }

        await using var deleteDb = new UnitFlow360DbContext(options);
        deleteDb.Items.Remove(await deleteDb.Items.SingleAsync(x => x.Id == itemId));
        await Assert.ThrowsAsync<DbUpdateException>(() => deleteDb.SaveChangesAsync());
    }
}
