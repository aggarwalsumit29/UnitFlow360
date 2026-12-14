using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using UnitFlow360.Core.Entities;
using UnitFlow360.Infrastructure.Data;
using UnitFlow360.Infrastructure.Services;
using Xunit;

namespace UnitFlow360.Tests;

public sealed class InventoryPersistenceTests
{
    private static async Task<(SqliteConnection Connection, DbContextOptions<UnitFlow360DbContext> Options, int ItemId)> CreateDatabase()
    {
        var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<UnitFlow360DbContext>().UseSqlite(connection).Options;
        await using var db = new UnitFlow360DbContext(options);
        await db.Database.MigrateAsync();
        var category = new ItemCategory { Name = "Raw Material" };
        db.ItemCategories.Add(category);
        await db.SaveChangesAsync();
        var item = new Item { Code = "RM001", Name = "Steel Rod", CategoryId = category.Id, UnitOfMeasure = "Kg" };
        db.Items.Add(item);
        await db.SaveChangesAsync();
        return (connection, options, item.Id);
    }

    [Fact]
    public async Task Confirmed_customer_orders_reduce_available_stock_but_not_physical_on_hand()
    {
        var (connection, options, itemId) = await CreateDatabase();
        await using var keepAlive = connection;
        await using (var db = new UnitFlow360DbContext(options))
        {
            var party = new Party { Code = "C001", Name = "Test Customer" };
            db.Parties.Add(party);
            await db.SaveChangesAsync();
            db.SalesOrders.Add(new SalesOrder
            {
                OrderNumber = "SO-2026-000001", PartyId = party.Id,
                PartyCodeSnapshot = party.Code, PartyNameSnapshot = party.Name,
                OrderDate = new DateTime(2026, 12, 6), Status = "Confirmed",
                Lines = { new SalesOrderLine
                {
                    ItemId = itemId, ItemCodeSnapshot = "RM001", ItemNameSnapshot = "Steel Rod",
                    UnitOfMeasureSnapshot = "Kg", Quantity = 6m, UnitPrice = 10m, DiscountPercent = 0m
                }}
            });
            await db.SaveChangesAsync();
        }
        InventoryService Service() => new(() => new UnitFlow360DbContext(options));
        var service = Service();
        service.PostMovement("Opening", new DateTime(2026, 12, 6), new[] { (itemId, 10m) });
        var row = Assert.Single(service.GetBalances());
        Assert.Equal(10m, row.OnHand);
        Assert.Equal(6m, row.Reserved);
        Assert.Equal(4m, row.Available);
    }

    [Fact]
    public async Task Stock_movements_persist_with_item_snapshots_and_ledger_lines()
    {
        var (connection, options, itemId) = await CreateDatabase();
        await using var keepAlive = connection;
        await using (var db = new UnitFlow360DbContext(options))
        {
            db.StockMovements.Add(new StockMovement
            {
                DocumentNumber = "ST-2026-000001", MovementType = "Opening",
                MovementDate = new DateTime(2026, 12, 6),
                Lines = { new StockMovementLine
                {
                    ItemId = itemId, ItemCodeSnapshot = "RM001",
                    ItemNameSnapshot = "Steel Rod", UnitOfMeasureSnapshot = "Kg", Quantity = 25.5m
                }}
            });
            await db.SaveChangesAsync();
            var item = await db.Items.SingleAsync(x => x.Id == itemId);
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
    public async Task Issue_cannot_reduce_stock_below_zero_and_valid_issue_updates_balance()
    {
        var (connection, options, itemId) = await CreateDatabase();
        await using var keepAlive = connection;
        InventoryService Service() => new(() => new UnitFlow360DbContext(options));
        var service = Service();
        service.PostMovement("Opening", new DateTime(2026, 12, 6), new[] { (itemId, 10m) });
        var error = Assert.Throws<InvalidOperationException>(() =>
            service.PostMovement("Issue", new DateTime(2026, 12, 6), new[] { (itemId, 10.001m) }));
        Assert.Contains("Insufficient stock", error.Message);
        Assert.Equal(10m, service.GetOnHand(itemId));
        service.PostMovement("Issue", new DateTime(2026, 12, 6), new[] { (itemId, 4.5m) });
        Assert.Equal(5.5m, service.GetOnHand(itemId));
    }

    [Fact]
    public async Task Reorder_and_target_levels_are_saved_and_returned_in_balance_report()
    {
        var (connection, options, itemId) = await CreateDatabase();
        await using var keepAlive = connection;
        await using (var db = new UnitFlow360DbContext(options))
        {
            var item = await db.Items.SingleAsync(x => x.Id == itemId);
            item.ReorderLevel = 5m;
            item.TargetStockLevel = 20m;
            await db.SaveChangesAsync();
        }
        InventoryService Service() => new(() => new UnitFlow360DbContext(options));
        var service = Service();
        service.PostMovement("Opening", new DateTime(2026, 12, 6), new[] { (itemId, 4m) });
        var row = Assert.Single(service.GetBalances());
        Assert.Equal(4m, row.OnHand);
        Assert.Equal(5m, row.ReorderLevel);
        Assert.Equal(20m, row.TargetStockLevel);
        Assert.Equal("Reorder", row.Status);
        Assert.Single(service.GetBalances(statusFilter: "Reorder required"));
        Assert.Empty(service.GetBalances(statusFilter: "In stock"));
    }

    [Fact]
    public async Task Item_ledger_shows_chronological_in_out_and_running_balance()
    {
        var (connection, options, itemId) = await CreateDatabase();
        await using var keepAlive = connection;
        InventoryService Service() => new(() => new UnitFlow360DbContext(options));
        var service = Service();
        service.PostMovement("Opening", new DateTime(2026, 12, 1), new[] { (itemId, 10m) }, "Opening");
        service.PostMovement("Receipt", new DateTime(2026, 12, 3), new[] { (itemId, 5m) }, "Supplier GRN");
        service.PostMovement("Issue", new DateTime(2026, 12, 4), new[] { (itemId, 4m) }, "Production");
        service.PostMovement("AdjustmentOut", new DateTime(2026, 12, 5), new[] { (itemId, 1m) }, "Damage");

        var rows = service.GetItemLedger(itemId);
        Assert.Equal(4, rows.Count);
        Assert.Equal(new[] { 10m, 5m, 0m, 0m }, rows.Select(x => x.StockIn));
        Assert.Equal(new[] { 0m, 0m, 4m, 1m }, rows.Select(x => x.StockOut));
        Assert.Equal(new[] { 10m, 15m, 11m, 10m }, rows.Select(x => x.Balance));
        Assert.Equal(new[] { "Opening", "Receipt", "Issue", "AdjustmentOut" }, rows.Select(x => x.MovementType));
    }

    [Fact]
    public async Task Stock_movement_restricts_deleting_referenced_item()
    {
        var (connection, options, itemId) = await CreateDatabase();
        await using var keepAlive = connection;
        await using (var db = new UnitFlow360DbContext(options))
        {
            db.StockMovements.Add(new StockMovement
            {
                DocumentNumber = "ST-2026-000002", MovementType = "Receipt",
                Lines = { new StockMovementLine
                {
                    ItemId = itemId, ItemCodeSnapshot = "RM001", ItemNameSnapshot = "Steel Rod",
                    UnitOfMeasureSnapshot = "Kg", Quantity = 3m
                }}
            });
            await db.SaveChangesAsync();
        }
        await using var deleteDb = new UnitFlow360DbContext(options);
        deleteDb.Items.Remove(await deleteDb.Items.SingleAsync(x => x.Id == itemId));
        await Assert.ThrowsAsync<DbUpdateException>(() => deleteDb.SaveChangesAsync());
    }

    [Fact]
    public async Task Quarantine_is_excluded_from_usable_stock_and_release_transfers_it_once()
    {
        var (connection, options, itemId) = await CreateDatabase();
        await using var keepAlive = connection;
        var date = new DateTime(2026, 12, 11);
        InventoryService Service() => new(() => new UnitFlow360DbContext(options));
        var service = Service();
        service.PostMovement("Opening", date, new[] { (itemId, 10m) }, "Opening stock");

        await using (var db = new UnitFlow360DbContext(options))
        {
            db.StockMovements.Add(new StockMovement
            {
                DocumentNumber = "ST-2026-000002", MovementType = "Quarantine",
                MovementDate = date, Reference = "PRT-2026-000001",
                Lines = { new StockMovementLine
                {
                    ItemId = itemId, ItemCodeSnapshot = "RM001", ItemNameSnapshot = "Steel Rod",
                    UnitOfMeasureSnapshot = "Kg", Quantity = 3m
                }}
            });
            await db.SaveChangesAsync();
        }

        Assert.Equal(10m, service.GetOnHand(itemId));
        Assert.Equal(10m, Assert.Single(service.GetBalances()).OnHand);
        Assert.Equal(3m, Assert.Single(service.GetQuarantinedBalances()).QuarantinedQuantity);

        var error = Assert.Throws<InvalidOperationException>(() =>
            service.ReleaseQuarantinedStock(date, new[] { (itemId, 3.001m) }));
        Assert.Contains("Release quantity exceeds quarantine balance", error.Message);
        Assert.Equal(10m, service.GetOnHand(itemId));
        Assert.Equal(3m, Assert.Single(service.GetQuarantinedBalances()).QuarantinedQuantity);

        var releaseNumber = service.ReleaseQuarantinedStock(date, new[] { (itemId, 2m) },
            "Inspection clearance", "Passed inspection");
        Assert.Equal("ST-2026-000003", releaseNumber);
        Assert.Equal(12m, service.GetOnHand(itemId));
        Assert.Equal(12m, Assert.Single(service.GetBalances()).OnHand);
        Assert.Equal(1m, Assert.Single(service.GetQuarantinedBalances()).QuarantinedQuantity);

        service.ReleaseQuarantinedStock(date, new[] { (itemId, 1m) });
        Assert.Equal(13m, service.GetOnHand(itemId));
        Assert.Empty(service.GetQuarantinedBalances());

        var ledger = service.GetItemLedger(itemId);
        Assert.Equal(new[] { 10m, 0m, 2m, 1m }, ledger.Select(x => x.StockIn));
        Assert.Equal(new[] { 0m, 0m, 0m, 0m }, ledger.Select(x => x.StockOut));
        Assert.Equal(new[] { 10m, 10m, 12m, 13m }, ledger.Select(x => x.Balance));
        Assert.Equal("QuarantineRelease", ledger[2].MovementType);
    }

    [Fact]
    public async Task Quarantine_release_rejects_duplicate_item_lines_and_invalid_quantities()
    {
        var (connection, options, itemId) = await CreateDatabase();
        await using var keepAlive = connection;
        var service = new InventoryService(() => new UnitFlow360DbContext(options));
        var date = new DateTime(2026, 12, 11);
        await using (var db = new UnitFlow360DbContext(options))
        {
            db.StockMovements.Add(new StockMovement
            {
                DocumentNumber = "ST-2026-000010", MovementType = "Quarantine",
                MovementDate = date,
                Lines = { new StockMovementLine
                {
                    ItemId = itemId, ItemCodeSnapshot = "RM001", ItemNameSnapshot = "Steel Rod",
                    UnitOfMeasureSnapshot = "Kg", Quantity = 5m
                }}
            });
            await db.SaveChangesAsync();
        }

        Assert.Throws<InvalidOperationException>(() => service.ReleaseQuarantinedStock(date,
            new[] { (itemId, 1m), (itemId, 1m) }));
        Assert.Throws<InvalidOperationException>(() => service.ReleaseQuarantinedStock(date,
            new[] { (itemId, 0m) }));
        Assert.Throws<InvalidOperationException>(() => service.ReleaseQuarantinedStock(date,
            new[] { (itemId, 1.0001m) }));
        Assert.Equal(5m, Assert.Single(service.GetQuarantinedBalances()).QuarantinedQuantity);
        Assert.Equal(0m, service.GetOnHand(itemId));
    }

    [Fact]
    public async Task Stock_register_filters_by_item_document_type_and_inclusive_date_range()
    {
        var (connection, options, itemId) = await CreateDatabase();
        await using var keepAlive = connection;
        InventoryService Service() => new(() => new UnitFlow360DbContext(options));
        var service = Service();

        service.PostMovement("Opening", new DateTime(2026, 12, 1), new[] { (itemId, 20m) }, "Opening balance");
        service.PostMovement("Receipt", new DateTime(2026, 12, 5), new[] { (itemId, 5m) }, "Supplier GRN");
        service.PostMovement("Issue", new DateTime(2026, 12, 10), new[] { (itemId, 3m) }, "Production");

        var all = service.GetMovementRegister();
        Assert.Equal(3, all.Count);
        Assert.Equal(new[] { "Issue", "Receipt", "Opening" }, all.Select(x => x.MovementType));

        var filtered = service.GetMovementRegister("RM001", "Issue",
            new DateTime(2026, 12, 10), new DateTime(2026, 12, 10));
        var row = Assert.Single(filtered);
        Assert.Equal("RM001", row.ItemCode);
        Assert.Equal("Issue", row.MovementType);
        Assert.Equal(3m, row.Quantity);
        Assert.Equal("Production", row.Reference);
    }

    [Fact]
    public async Task Stock_register_rejects_reversed_date_range()
    {
        var (connection, options, _) = await CreateDatabase();
        await using var keepAlive = connection;
        var service = new InventoryService(() => new UnitFlow360DbContext(options));

        var error = Assert.Throws<InvalidOperationException>(() => service.GetMovementRegister(
            fromDate: new DateTime(2026, 12, 11), toDate: new DateTime(2026, 12, 10)));
        Assert.Contains("start date cannot be later", error.Message);
    }


}