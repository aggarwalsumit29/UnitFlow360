using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using UnitFlow360.Core.Entities;
using UnitFlow360.Infrastructure.Data;
using UnitFlow360.Infrastructure.Services;
using Xunit;

namespace UnitFlow360.Tests;

public sealed class SupplierReturnWorkflowTests
{
    [Fact]
    public void Supplier_return_reduces_stock_once_and_tracks_replacement_order()
    {
        using var connection = new SqliteConnection("Data Source=:memory:");
        connection.Open();
        var options = new DbContextOptionsBuilder<UnitFlow360DbContext>().UseSqlite(connection).Options;
        int supplierId, receiptLineId, itemId;
        using (var db = new UnitFlow360DbContext(options))
        {
            db.Database.Migrate();
            var category = new ItemCategory { Name = "Supplier Return Test" };
            var supplier = new Supplier { Code = "SRT-01", Name = "Return Supplier", IsActive = true };
            db.ItemCategories.Add(category);
            db.Suppliers.Add(supplier);
            db.SaveChanges();
            var item = new Item { Code = "SRT-ITEM", Name = "Return Test Item", CategoryId = category.Id, UnitOfMeasure = "Nos", IsActive = true };
            db.Items.Add(item);
            db.SaveChanges();
            var po = new PurchaseOrder
            {
                OrderNumber = "PO-TEST-01", OrderDate = DateTime.Today, SupplierId = supplier.Id,
                SupplierCodeSnapshot = supplier.Code, SupplierNameSnapshot = supplier.Name, Status = "Received"
            };
            po.Lines.Add(new PurchaseOrderLine
            {
                ItemId = item.Id, ItemCodeSnapshot = item.Code, ItemNameSnapshot = item.Name,
                UnitOfMeasureSnapshot = item.UnitOfMeasure, OrderedQuantity = 10m, UnitCost = 50m
            });
            db.PurchaseOrders.Add(po);
            db.SaveChanges();
            var receipt = new GoodsReceipt
            {
                ReceiptNumber = "GRN-TEST-01", ReceiptDate = DateTime.Today, PurchaseOrderId = po.Id,
                PurchaseOrderNumberSnapshot = po.OrderNumber, SupplierId = supplier.Id,
                SupplierNameSnapshot = supplier.Name, Status = "Posted"
            };
            receipt.Lines.Add(new GoodsReceiptLine
            {
                PurchaseOrderLineId = po.Lines.Single().Id, ItemId = item.Id,
                ItemCodeSnapshot = item.Code, ItemNameSnapshot = item.Name,
                UnitOfMeasureSnapshot = item.UnitOfMeasure, AcceptedQuantity = 10m
            });
            db.GoodsReceipts.Add(receipt);
            var receiptMovement = new StockMovement
            {
                DocumentNumber = "ST-TEST-01", MovementType = "Receipt", MovementDate = DateTime.Today,
                Reference = receipt.ReceiptNumber
            };
            receiptMovement.Lines.Add(new StockMovementLine
            {
                ItemId = item.Id, ItemCodeSnapshot = item.Code, ItemNameSnapshot = item.Name,
                UnitOfMeasureSnapshot = item.UnitOfMeasure, Quantity = 10m
            });
            db.StockMovements.Add(receiptMovement);
            db.SaveChanges();
            supplierId = supplier.Id;
            itemId = item.Id;
            receiptLineId = receipt.Lines.Single().Id;
        }

        var service = new SupplierReturnService(() => new UnitFlow360DbContext(options));
        var number = service.CreateAndPostReturn(supplierId, DateTime.Today,
            new[] { new SupplierReturnLineInput(receiptLineId, 3m, "Damaged on arrival") }, "SUP-DC-99");
        Assert.Equal(7m, new InventoryService(() => new UnitFlow360DbContext(options))
            .GetBalances().Single(x => x.ItemId == itemId).OnHand);
        Assert.Equal(7m, service.GetReturnableLines(supplierId).Single().PendingReturn);

        var procurement = new ProcurementService(() => new UnitFlow360DbContext(options));
        var insufficientReplacementPo = procurement.CreateDraftPurchaseOrder(supplierId, DateTime.Today,
            DateTime.Today.AddDays(2), new[] { new PurchaseOrderLineInput(itemId, 2m, 50m) });
        procurement.ConfirmPurchaseOrder(insufficientReplacementPo);
        Assert.Throws<InvalidOperationException>(() => service.LinkReplacementPurchaseOrder(number, insufficientReplacementPo));

        var replacementPo = procurement.CreateDraftPurchaseOrder(supplierId, DateTime.Today, DateTime.Today.AddDays(2),
            new[] { new PurchaseOrderLineInput(itemId, 3m, 50m) });
        procurement.ConfirmPurchaseOrder(replacementPo);
        service.LinkReplacementPurchaseOrder(number, replacementPo);
        var registerRow = Assert.Single(service.GetRegister(number));
        Assert.Equal("Ordered", registerRow.ReplacementStatus);
        Assert.Equal(replacementPo, registerRow.ReplacementPurchaseOrderNumber);
        var replacementLineId = Assert.Single(procurement.GetPurchaseOrder(replacementPo)!.Lines).Id;

        procurement.ReceiveGoods(replacementPo, DateTime.Today,
            new[] { new GoodsReceiptLineInput(replacementLineId, 1m, 0m, null) });
        Assert.Equal("PartiallyReceived", Assert.Single(service.GetRegister(number)).ReplacementStatus);

        procurement.ReceiveGoods(replacementPo, DateTime.Today,
            new[] { new GoodsReceiptLineInput(replacementLineId, 2m, 0m, null) });
        Assert.Equal("Received", Assert.Single(service.GetRegister(number)).ReplacementStatus);
    }

    [Fact]
    public void Supplier_return_blocks_over_return_and_wrong_supplier()
    {
        using var connection = new SqliteConnection("Data Source=:memory:");
        connection.Open();
        var options = new DbContextOptionsBuilder<UnitFlow360DbContext>().UseSqlite(connection).Options;
        int supplierId, otherSupplierId, receiptLineId, itemId;
        using (var db = new UnitFlow360DbContext(options))
        {
            db.Database.Migrate();
            var category = new ItemCategory { Name = "Supplier Return Validation" };
            var supplier = new Supplier { Code = "SRT-02", Name = "Original Supplier", IsActive = true };
            var other = new Supplier { Code = "SRT-03", Name = "Other Supplier", IsActive = true };
            db.ItemCategories.Add(category);
            db.Suppliers.AddRange(supplier, other);
            db.SaveChanges();
            var item = new Item { Code = "SRT-ITEM-2", Name = "Validation Item", CategoryId = category.Id, UnitOfMeasure = "Nos" };
            db.Items.Add(item);
            db.SaveChanges();
            var po = new PurchaseOrder { OrderNumber = "PO-TEST-02", OrderDate = DateTime.Today,
                SupplierId = supplier.Id, SupplierCodeSnapshot = supplier.Code, SupplierNameSnapshot = supplier.Name, Status = "Received" };
            po.Lines.Add(new PurchaseOrderLine { ItemId = item.Id, ItemCodeSnapshot = item.Code,
                ItemNameSnapshot = item.Name, UnitOfMeasureSnapshot = item.UnitOfMeasure, OrderedQuantity = 5m, UnitCost = 10m });
            db.PurchaseOrders.Add(po);
            db.SaveChanges();
            var receipt = new GoodsReceipt { ReceiptNumber = "GRN-TEST-02", ReceiptDate = DateTime.Today,
                PurchaseOrderId = po.Id, PurchaseOrderNumberSnapshot = po.OrderNumber, SupplierId = supplier.Id,
                SupplierNameSnapshot = supplier.Name, Status = "Posted" };
            receipt.Lines.Add(new GoodsReceiptLine { PurchaseOrderLineId = po.Lines.Single().Id, ItemId = item.Id,
                ItemCodeSnapshot = item.Code, ItemNameSnapshot = item.Name, UnitOfMeasureSnapshot = item.UnitOfMeasure, AcceptedQuantity = 5m });
            db.GoodsReceipts.Add(receipt);
            var movement = new StockMovement { DocumentNumber = "ST-TEST-02", MovementType = "Receipt", MovementDate = DateTime.Today };
            movement.Lines.Add(new StockMovementLine { ItemId = item.Id, ItemCodeSnapshot = item.Code,
                ItemNameSnapshot = item.Name, UnitOfMeasureSnapshot = item.UnitOfMeasure, Quantity = 5m });
            db.StockMovements.Add(movement);
            db.SaveChanges();
            supplierId = supplier.Id; otherSupplierId = other.Id; receiptLineId = receipt.Lines.Single().Id; itemId = item.Id;
        }
        var service = new SupplierReturnService(() => new UnitFlow360DbContext(options));
        Assert.Throws<InvalidOperationException>(() => service.CreateAndPostReturn(otherSupplierId, DateTime.Today,
            new[] { new SupplierReturnLineInput(receiptLineId, 1m, "Wrong supplier") }));
        var returnNumber = service.CreateAndPostReturn(supplierId, DateTime.Today,
            new[] { new SupplierReturnLineInput(receiptLineId, 4m, "Initial return") });
        Assert.Throws<InvalidOperationException>(() => service.CreateAndPostReturn(supplierId, DateTime.Today,
            new[] { new SupplierReturnLineInput(receiptLineId, 2m, "Exceeds remaining accepted quantity") }));

        var wrongSupplierPo = new ProcurementService(() => new UnitFlow360DbContext(options))
            .CreateDraftPurchaseOrder(otherSupplierId, DateTime.Today, null,
                new[] { new PurchaseOrderLineInput(itemId, 1m, 10m) });
        Assert.Throws<InvalidOperationException>(() => service.LinkReplacementPurchaseOrder(returnNumber, wrongSupplierPo));
    }
}
