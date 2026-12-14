using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using UnitFlow360.Core.Entities;
using UnitFlow360.Infrastructure.Data;
using UnitFlow360.Infrastructure.Services;
using Xunit;

namespace UnitFlow360.Tests;

public sealed class PackingWorkflowTests
{
    private static async Task<(SqliteConnection Connection, DbContextOptions<UnitFlow360DbContext> Options, int OrderLineId)> CreateDatabase()
    {
        var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<UnitFlow360DbContext>().UseSqlite(connection).Options;
        await using var db = new UnitFlow360DbContext(options);
        await db.Database.EnsureCreatedAsync();
        var category = new ItemCategory { Name = "Finished Goods" };
        var party = new Party { Code = "C001", Name = "Customer One" };
        db.AddRange(category, party);
        await db.SaveChangesAsync();
        var item = new Item { Code = "FG-001", Name = "Finished Product", CategoryId = category.Id, UnitOfMeasure = "Nos" };
        db.Items.Add(item);
        await db.SaveChangesAsync();
        var order = new SalesOrder
        {
            OrderNumber = "SO-2026-000001", PartyId = party.Id,
            PartyCodeSnapshot = party.Code, PartyNameSnapshot = party.Name,
            OrderDate = new DateTime(2026, 12, 1), Status = "Confirmed",
            Lines = { new SalesOrderLine
            {
                ItemId = item.Id, ItemCodeSnapshot = item.Code, ItemNameSnapshot = item.Name,
                UnitOfMeasureSnapshot = item.UnitOfMeasure, Quantity = 10m, UnitPrice = 100m
            }}
        };
        db.SalesOrders.Add(order);
        await db.SaveChangesAsync();
        return (connection, options, order.Lines.Single().Id);
    }

    [Fact]
    public async Task Packing_posts_partial_quantity_and_leaves_balance_to_pack()
    {
        var (connection, options, lineId) = await CreateDatabase();
        await using var keepAlive = connection;
        var service = new PackingService(() => new UnitFlow360DbContext(options));
        var number = service.CreatePacking("SO-2026-000001", new DateTime(2026, 12, 11),
            new[] { new PackingLineRequest(lineId, 4m) }, "First carton batch");
        Assert.StartsWith("PK-2026-", number);
        var remaining = Assert.Single(service.GetPackableLines("SO-2026-000001"));
        Assert.Equal(4m, remaining.PackedAvailable);
        Assert.Equal(6m, remaining.RemainingToPack);
        var register = Assert.Single(service.GetRegister("SO-2026"));
        Assert.Equal(number, register.PackingNumber);
        Assert.Equal(4m, register.TotalQuantity);
    }

    [Fact]
    public async Task Packing_prevents_cumulative_overpacking()
    {
        var (connection, options, lineId) = await CreateDatabase();
        await using var keepAlive = connection;
        var service = new PackingService(() => new UnitFlow360DbContext(options));
        service.CreatePacking("SO-2026-000001", DateTime.Today,
            new[] { new PackingLineRequest(lineId, 7m) });
        Assert.Throws<InvalidOperationException>(() => service.CreatePacking("SO-2026-000001",
            DateTime.Today, new[] { new PackingLineRequest(lineId, 4m) }));
        var remaining = Assert.Single(service.GetPackableLines("SO-2026-000001"));
        Assert.Equal(7m, remaining.PackedAvailable);
        Assert.Equal(3m, remaining.RemainingToPack);
    }

    [Fact]
    public void Packing_validation_rejects_empty_duplicate_and_invalid_quantities()
    {
        Assert.Throws<InvalidOperationException>(() => PackingService.ValidateRequests(Array.Empty<PackingLineRequest>()));
        Assert.Throws<InvalidOperationException>(() => PackingService.ValidateRequests(new[]
        {
            new PackingLineRequest(1, 1m), new PackingLineRequest(1, 2m)
        }));
        Assert.Throws<InvalidOperationException>(() => PackingService.ValidateRequests(new[] { new PackingLineRequest(1, 0m) }));
        Assert.Throws<InvalidOperationException>(() => PackingService.ValidateRequests(new[] { new PackingLineRequest(1, 1.0001m) }));
    }

    [Fact]
    public async Task Dispatch_requires_packed_stock_and_links_dispatch_to_consumed_pack_lines()
    {
        var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await using var keepAlive = connection;
        var options = new DbContextOptionsBuilder<UnitFlow360DbContext>().UseSqlite(connection).Options;
        int partyId;
        int itemId;
        int orderLineId;
        await using (var db = new UnitFlow360DbContext(options))
        {
            await db.Database.EnsureCreatedAsync();
            var category = new ItemCategory { Name = "Finished Goods" };
            var party = new Party { Code = "C002", Name = "Packing Customer" };
            db.AddRange(category, party);
            await db.SaveChangesAsync();
            var item = new Item { Code = "FG-002", Name = "Packed Product", CategoryId = category.Id, UnitOfMeasure = "Nos" };
            db.Items.Add(item);
            await db.SaveChangesAsync();
            var order = new SalesOrder
            {
                OrderNumber = "SO-2026-000002", PartyId = party.Id,
                PartyCodeSnapshot = party.Code, PartyNameSnapshot = party.Name,
                OrderDate = DateTime.Today, Status = "Confirmed",
                Lines = { new SalesOrderLine
                {
                    ItemId = item.Id, ItemCodeSnapshot = item.Code, ItemNameSnapshot = item.Name,
                    UnitOfMeasureSnapshot = item.UnitOfMeasure, Quantity = 10m, UnitPrice = 50m
                }}
            };
            db.SalesOrders.Add(order);
            db.StockMovements.Add(new StockMovement
            {
                DocumentNumber = "OPEN-1", MovementType = "Opening", MovementDate = DateTime.Today,
                Lines = { new StockMovementLine
                {
                    ItemId = item.Id, ItemCodeSnapshot = item.Code, ItemNameSnapshot = item.Name,
                    UnitOfMeasureSnapshot = item.UnitOfMeasure, Quantity = 10m
                }}
            });
            await db.SaveChangesAsync();
            partyId = party.Id;
            itemId = item.Id;
            orderLineId = order.Lines.Single().Id;
        }

        var packing = new PackingService(() => new UnitFlow360DbContext(options));
        var dispatch = new DispatchService(() => new UnitFlow360DbContext(options));
        Assert.Throws<InvalidOperationException>(() => dispatch.CreateConsolidatedDispatch(
            partyId, DateTime.Today, new[] { new DispatchLineRequest(orderLineId, 2m) }));
        packing.CreatePacking("SO-2026-000002", DateTime.Today,
            new[] { new PackingLineRequest(orderLineId, 4m) });

        dispatch.CreateConsolidatedDispatch(partyId, DateTime.Today,
            new[] { new DispatchLineRequest(orderLineId, 2m) });
        await using var verify = new UnitFlow360DbContext(options);
        var postedLine = await verify.DispatchLines.Include(x => x.PackingLine).SingleAsync();
        Assert.NotNull(postedLine.PackingLine);
        Assert.Equal(2m, postedLine.Quantity);
        Assert.Equal(2m, Assert.Single(packing.GetPackableLines("SO-2026-000002")).PackedAvailable);
        Assert.Throws<InvalidOperationException>(() => dispatch.CreateConsolidatedDispatch(
            partyId, DateTime.Today, new[] { new DispatchLineRequest(orderLineId, 3m) }));
        var inventory = new InventoryService(() => new UnitFlow360DbContext(options));
        Assert.Equal(8m, inventory.GetOnHand(itemId));
    }

    [Fact]
    public void Packable_line_calculation_tracks_packed_not_yet_dispatched_and_remaining_to_pack()
    {
        var line = new SalesOrderLine
        {
            Id = 10, ItemId = 20, ItemCodeSnapshot = "FG-001", ItemNameSnapshot = "Finished Product",
            UnitOfMeasureSnapshot = "Nos", Quantity = 10m
        };
        var row = Assert.Single(PackingService.BuildPackableLines(
            new[] { line },
            new Dictionary<int, decimal> { [10] = 2m },
            new Dictionary<int, decimal> { [10] = 6m },
            new Dictionary<int, decimal> { [10] = 2m }));
        Assert.Equal(4m, row.PackedAvailable);
        Assert.Equal(4m, row.RemainingToPack);
        Assert.Equal(2m, row.Dispatched);
    }
}
