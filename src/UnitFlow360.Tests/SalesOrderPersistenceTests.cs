using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using UnitFlow360.Core.Entities;
using UnitFlow360.Infrastructure.Data;
using Xunit;

namespace UnitFlow360.Tests;

public sealed class SalesOrderPersistenceTests
{
    [Fact]
    public async Task Sales_order_and_lines_persist_with_historical_snapshots()
    {
        var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await using var keepAlive = connection;
        var options = new DbContextOptionsBuilder<UnitFlow360DbContext>().UseSqlite(connection).Options;

        await using (var db = new UnitFlow360DbContext(options))
        {
            await db.Database.MigrateAsync();
            var category = new ItemCategory { Name = "Finished Goods" };
            var party = new Party { Code = "C001", Name = "Customer One" };
            db.AddRange(category, party);
            await db.SaveChangesAsync();
            var item = new Item { Code = "ITM001", Name = "Sample Item", CategoryId = category.Id, UnitOfMeasure = "Nos" };
            db.Items.Add(item);
            await db.SaveChangesAsync();

            db.SalesOrders.Add(new SalesOrder
            {
                OrderNumber = "SO-2026-000001", PartyId = party.Id,
                PartyCodeSnapshot = party.Code, PartyNameSnapshot = party.Name,
                OrderDate = new DateTime(2026, 12, 5), Status = "Draft",
                Lines = { new SalesOrderLine
                {
                    ItemId = item.Id, ItemCodeSnapshot = item.Code,
                    ItemNameSnapshot = item.Name, UnitOfMeasureSnapshot = item.UnitOfMeasure,
                    Quantity = 12.5m, UnitPrice = 100m, DiscountPercent = 5m
                }}
            });
            await db.SaveChangesAsync();
            party.Name = "Renamed Customer";
            item.Name = "Renamed Item";
            await db.SaveChangesAsync();
        }

        await using var verify = new UnitFlow360DbContext(options);
        var order = await verify.SalesOrders.Include(x => x.Lines).SingleAsync();
        Assert.Equal("Customer One", order.PartyNameSnapshot);
        Assert.Equal("Sample Item", order.Lines.Single().ItemNameSnapshot);
        Assert.Equal(12.5m, order.Lines.Single().Quantity);
    }

    [Fact]
    public async Task Sales_order_restricts_deleting_referenced_party()
    {
        var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await using var keepAlive = connection;
        var options = new DbContextOptionsBuilder<UnitFlow360DbContext>().UseSqlite(connection).Options;

        await using var db = new UnitFlow360DbContext(options);
        await db.Database.MigrateAsync();
        var party = new Party { Code = "C002", Name = "Protected Customer" };
        db.Parties.Add(party);
        await db.SaveChangesAsync();
        db.SalesOrders.Add(new SalesOrder
        {
            OrderNumber = "SO-2026-000002", PartyId = party.Id,
            PartyCodeSnapshot = party.Code, PartyNameSnapshot = party.Name,
            OrderDate = DateTime.Today, Status = "Draft"
        });
        await db.SaveChangesAsync();
        // Use a fresh context so EF Core does not attempt client-side relationship
        // fix-up before SQLite enforces the configured Restrict foreign key.
        await using var deleteDb = new UnitFlow360DbContext(options);
        var partyToDelete = await deleteDb.Parties.SingleAsync(x => x.Id == party.Id);
        deleteDb.Parties.Remove(partyToDelete);
        await Assert.ThrowsAsync<DbUpdateException>(() => deleteDb.SaveChangesAsync());
    }
}