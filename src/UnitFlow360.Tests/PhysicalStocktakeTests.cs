using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using UnitFlow360.Core.Entities;
using UnitFlow360.Infrastructure.Data;
using UnitFlow360.Infrastructure.Services;
using Xunit;

namespace UnitFlow360.Tests;

public sealed class PhysicalStocktakeTests
{
    private static async Task<(SqliteConnection Connection, DbContextOptions<UnitFlow360DbContext> Options, int ItemId)> CreateDatabase()
    {
        var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<UnitFlow360DbContext>().UseSqlite(connection).Options;
        await using var db = new UnitFlow360DbContext(options);
        await db.Database.EnsureCreatedAsync();
        var category = new ItemCategory { Name = "Materials" };
        db.ItemCategories.Add(category);
        await db.SaveChangesAsync();
        var item = new Item { Code = "MAT-001", Name = "Steel Rod", CategoryId = category.Id, UnitOfMeasure = "Kg" };
        db.Items.Add(item);
        await db.SaveChangesAsync();
        return (connection, options, item.Id);
    }

    [Fact]
    public async Task Stocktake_posts_signed_variance_atomically_and_updates_on_hand_and_ledger()
    {
        var (connection, options, itemId) = await CreateDatabase();
        await using var keepAlive = connection;
        InventoryService Service() => new(() => new UnitFlow360DbContext(options));
        var service = Service();
        service.PostMovement("Opening", new DateTime(2026, 12, 1), new[] { (itemId, 10m) });
        var document = service.PostStocktake(new[] { (itemId, 7.5m) }, new DateTime(2026, 12, 11), "COUNT-01");
        Assert.StartsWith("SC-2026-", document);
        Assert.Equal(7.5m, service.GetOnHand(itemId));
        var ledger = service.GetItemLedger(itemId);
        Assert.Equal(2, ledger.Count);
        Assert.Equal("StocktakeDelta", ledger[1].MovementType);
        Assert.Equal(2.5m, ledger[1].StockOut);
        Assert.Equal(7.5m, ledger[1].Balance);
    }

    [Fact]
    public async Task Stocktake_can_correct_zero_system_stock_to_positive_count()
    {
        var (connection, options, itemId) = await CreateDatabase();
        await using var keepAlive = connection;
        var service = new InventoryService(() => new UnitFlow360DbContext(options));
        service.PostStocktake(new[] { (itemId, 4m) }, new DateTime(2026, 12, 11));
        Assert.Equal(4m, service.GetOnHand(itemId));
        Assert.Equal(4m, Assert.Single(service.GetItemLedger(itemId)).StockIn);
    }

    [Fact]
    public async Task Stocktake_rejects_negative_duplicate_and_over_precision_counts()
    {
        var (connection, options, itemId) = await CreateDatabase();
        await using var keepAlive = connection;
        var service = new InventoryService(() => new UnitFlow360DbContext(options));
        Assert.Throws<InvalidOperationException>(() => service.PostStocktake(new[] { (itemId, -1m) }, DateTime.Today));
        Assert.Throws<InvalidOperationException>(() => service.PostStocktake(new[] { (itemId, 1m), (itemId, 2m) }, DateTime.Today));
        Assert.Throws<InvalidOperationException>(() => service.PostStocktake(new[] { (itemId, 1.0001m) }, DateTime.Today));
        Assert.Equal(0m, service.GetOnHand(itemId));
        Assert.Empty(service.GetLedger());
    }

    [Fact]
    public async Task Stocktake_rejects_no_difference_without_creating_a_document()
    {
        var (connection, options, itemId) = await CreateDatabase();
        await using var keepAlive = connection;
        var service = new InventoryService(() => new UnitFlow360DbContext(options));
        service.PostMovement("Opening", DateTime.Today, new[] { (itemId, 5m) });
        Assert.Throws<InvalidOperationException>(() => service.PostStocktake(new[] { (itemId, 5m) }, DateTime.Today));
        Assert.Single(service.GetLedger());
    }

    [Fact]
    public async Task Stocktake_rejects_a_count_date_before_a_later_stock_movement()
    {
        var (connection, options, itemId) = await CreateDatabase();
        await using var keepAlive = connection;
        var service = new InventoryService(() => new UnitFlow360DbContext(options));
        service.PostMovement("Opening", new DateTime(2026, 12, 10), new[] { (itemId, 6m) });
        Assert.Throws<InvalidOperationException>(() => service.PostStocktake(
            new[] { (itemId, 4m) }, new DateTime(2026, 12, 9)));
        Assert.Equal(6m, service.GetOnHand(itemId));
        Assert.Single(service.GetLedger());
    }

    [Fact]
    public async Task Stocktake_preview_rows_show_current_system_quantity()
    {
        var (connection, options, itemId) = await CreateDatabase();
        await using var keepAlive = connection;
        var service = new InventoryService(() => new UnitFlow360DbContext(options));
        service.PostMovement("Opening", DateTime.Today, new[] { (itemId, 8m) });
        var row = Assert.Single(service.GetStocktakeItems("MAT"));
        Assert.Equal(itemId, row.ItemId);
        Assert.Equal(8m, row.SystemQuantity);
    }
}
