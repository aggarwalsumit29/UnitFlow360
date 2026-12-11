using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using UnitFlow360.Core.Entities;
using UnitFlow360.Infrastructure.Data;
using UnitFlow360.Infrastructure.Services;
using Xunit;

namespace UnitFlow360.Tests;

public sealed class CustomerReturnWorkflowTests
{
    [Fact]
    public void Customer_return_restock_adds_usable_stock_and_hold_dispositions_do_not()
    {
        using var connection = new SqliteConnection("Data Source=:memory:");
        connection.Open();
        var options = new DbContextOptionsBuilder<UnitFlow360DbContext>().UseSqlite(connection).Options;
        int partyId, itemId, dispatchLineId;

        using (var db = new UnitFlow360DbContext(options))
        {
            db.Database.Migrate();
            var category = new ItemCategory { Name = "Customer Return Workflow" };
            var party = new Party { Code = "CRT-01", Name = "Customer Return Party", IsActive = true };
            db.ItemCategories.Add(category);
            db.Parties.Add(party);
            db.SaveChanges();

            var item = new Item
            {
                Code = "CRT-ITEM-01", Name = "Returned Item", CategoryId = category.Id,
                UnitOfMeasure = "Nos", IsActive = true
            };
            db.Items.Add(item);
            db.SaveChanges();

            var order = new SalesOrder
            {
                OrderNumber = "SO-CRT-01", PartyId = party.Id, PartyCodeSnapshot = party.Code,
                PartyNameSnapshot = party.Name, OrderDate = DateTime.Today, Status = "Dispatched"
            };
            order.Lines.Add(new SalesOrderLine
            {
                ItemId = item.Id, ItemCodeSnapshot = item.Code, ItemNameSnapshot = item.Name,
                UnitOfMeasureSnapshot = item.UnitOfMeasure, Quantity = 5m, UnitPrice = 100m
            });
            db.SalesOrders.Add(order);
            db.SaveChanges();

            var dispatch = new DispatchDocument
            {
                DispatchNumber = "DSP-CRT-000001", DispatchDate = DateTime.Today,
                PartyId = party.Id, PartyCodeSnapshot = party.Code,
                PartyNameSnapshot = party.Name, Status = "Posted"
            };
            dispatch.Lines.Add(new DispatchLine
            {
                SalesOrderLineId = order.Lines.Single().Id, ItemId = item.Id,
                ItemCodeSnapshot = item.Code, ItemNameSnapshot = item.Name,
                UnitOfMeasureSnapshot = item.UnitOfMeasure, Quantity = 5m
            });
            db.DispatchDocuments.Add(dispatch);

            var receipt = new StockMovement
            {
                DocumentNumber = "ST-CRT-000001", MovementType = "Receipt",
                MovementDate = DateTime.Today, Reference = "Opening test stock"
            };
            receipt.Lines.Add(new StockMovementLine
            {
                ItemId = item.Id, ItemCodeSnapshot = item.Code, ItemNameSnapshot = item.Name,
                UnitOfMeasureSnapshot = item.UnitOfMeasure, Quantity = 10m
            });
            var issue = new StockMovement
            {
                DocumentNumber = "ST-CRT-000002", MovementType = "Issue",
                MovementDate = DateTime.Today, Reference = "DSP-CRT-000001"
            };
            issue.Lines.Add(new StockMovementLine
            {
                ItemId = item.Id, ItemCodeSnapshot = item.Code, ItemNameSnapshot = item.Name,
                UnitOfMeasureSnapshot = item.UnitOfMeasure, Quantity = 5m
            });
            db.StockMovements.AddRange(receipt, issue);
            db.SaveChanges();
            partyId = party.Id;
            itemId = item.Id;
            dispatchLineId = dispatch.Lines.Single().Id;
        }

        var service = new PartyMaterialReturnService(() => new UnitFlow360DbContext(options));
        var restockReturn = service.ReceiveReturn(partyId, DateTime.Today,
            new[] { new PartyReturnLineInput(dispatchLineId, 2m, "Restock") });
        var holdReturn = service.ReceiveReturn(partyId, DateTime.Today,
            new[] { new PartyReturnLineInput(dispatchLineId, 1m, "Quarantine") });

        var balance = new InventoryService(() => new UnitFlow360DbContext(options))
            .GetBalances().Single(x => x.ItemId == itemId);
        Assert.Equal(7m, balance.OnHand);
        Assert.Equal(7m, balance.Available);
        Assert.Equal(2m, service.GetReturnableLines(partyId).Single().Pending);
        var summary = service.GetDispositionSummary();
        Assert.Equal(2, summary.Count);
        Assert.Equal(2m, summary.Single(x => x.Disposition == "Restock").TotalQuantity);
        Assert.Equal(1m, summary.Single(x => x.Disposition == "Quarantine").TotalQuantity);
        Assert.Equal(2, service.GetReturns().Count);
        Assert.NotEqual(restockReturn, holdReturn);
    }

    [Fact]
    public void Customer_return_tracks_partial_quantities_and_rejects_over_return_and_wrong_party()
    {
        using var connection = new SqliteConnection("Data Source=:memory:");
        connection.Open();
        var options = new DbContextOptionsBuilder<UnitFlow360DbContext>().UseSqlite(connection).Options;
        int partyId, otherPartyId, dispatchLineId;

        using (var db = new UnitFlow360DbContext(options))
        {
            db.Database.Migrate();
            var category = new ItemCategory { Name = "Customer Return Validation" };
            var party = new Party { Code = "CRT-02", Name = "Original Customer", IsActive = true };
            var other = new Party { Code = "CRT-03", Name = "Other Customer", IsActive = true };
            db.ItemCategories.Add(category);
            db.Parties.AddRange(party, other);
            db.SaveChanges();
            var item = new Item { Code = "CRT-ITEM-02", Name = "Validation Item", CategoryId = category.Id, UnitOfMeasure = "Nos" };
            db.Items.Add(item);
            db.SaveChanges();
            var order = new SalesOrder
            {
                OrderNumber = "SO-CRT-02", PartyId = party.Id, PartyCodeSnapshot = party.Code,
                PartyNameSnapshot = party.Name, OrderDate = DateTime.Today, Status = "Dispatched"
            };
            order.Lines.Add(new SalesOrderLine
            {
                ItemId = item.Id, ItemCodeSnapshot = item.Code, ItemNameSnapshot = item.Name,
                UnitOfMeasureSnapshot = item.UnitOfMeasure, Quantity = 5m, UnitPrice = 10m
            });
            db.SalesOrders.Add(order);
            db.SaveChanges();
            var dispatch = new DispatchDocument
            {
                DispatchNumber = "DSP-CRT-000002", DispatchDate = DateTime.Today,
                PartyId = party.Id, PartyCodeSnapshot = party.Code,
                PartyNameSnapshot = party.Name, Status = "Posted"
            };
            dispatch.Lines.Add(new DispatchLine
            {
                SalesOrderLineId = order.Lines.Single().Id, ItemId = item.Id,
                ItemCodeSnapshot = item.Code, ItemNameSnapshot = item.Name,
                UnitOfMeasureSnapshot = item.UnitOfMeasure, Quantity = 5m
            });
            db.DispatchDocuments.Add(dispatch);
            db.SaveChanges();
            partyId = party.Id;
            otherPartyId = other.Id;
            dispatchLineId = dispatch.Lines.Single().Id;
        }

        var service = new PartyMaterialReturnService(() => new UnitFlow360DbContext(options));
        Assert.Throws<InvalidOperationException>(() => service.ReceiveReturn(otherPartyId, DateTime.Today,
            new[] { new PartyReturnLineInput(dispatchLineId, 1m, "Restock") }));

        var number = service.ReceiveReturn(partyId, DateTime.Today,
            new[] { new PartyReturnLineInput(dispatchLineId, 4m, "Repair") });
        Assert.StartsWith($"PRT-{DateTime.Today:yyyy}-", number);
        Assert.Equal(1m, Assert.Single(service.GetReturnableLines(partyId)).Pending);
        Assert.Throws<InvalidOperationException>(() => service.ReceiveReturn(partyId, DateTime.Today,
            new[] { new PartyReturnLineInput(dispatchLineId, 2m, "Restock") }));
        Assert.Throws<InvalidOperationException>(() => service.ReceiveReturn(partyId, DateTime.Today,
            new[] { new PartyReturnLineInput(dispatchLineId, 1.0001m, "Restock") }));
        Assert.Throws<InvalidOperationException>(() => service.ReceiveReturn(partyId, DateTime.Today,
            new[] { new PartyReturnLineInput(dispatchLineId, 1m, "Unknown") }));
        Assert.Equal(4m, Assert.Single(service.GetDispositionSummary()).TotalQuantity);
        Assert.Single(service.GetReturns(number));
    }
}
