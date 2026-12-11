using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using UnitFlow360.Core.Entities;
using UnitFlow360.Infrastructure.Data;
using UnitFlow360.Infrastructure.Services;
using Xunit;

namespace UnitFlow360.Tests;

public sealed class ProcurementAnalyticsPostedReceiptTests
{
    [Fact]
    public void Procurement_reports_ignore_unposted_goods_receipts()
    {
        using var connection = new SqliteConnection("Data Source=:memory:");
        connection.Open();
        var options = new DbContextOptionsBuilder<UnitFlow360DbContext>().UseSqlite(connection).Options;
        var today = DateTime.Today;
        int itemId;

        using (var db = new UnitFlow360DbContext(options))
        {
            db.Database.Migrate();
            var category = new ItemCategory { Name = "Analytics Posted Receipt Test" };
            var supplier = new Supplier { Code = "AN-01", Name = "Analytics Supplier", IsActive = true };
            db.ItemCategories.Add(category);
            db.Suppliers.Add(supplier);
            db.SaveChanges();

            var item = new Item
            {
                Code = "AN-ITEM-01", Name = "Analytics Item", CategoryId = category.Id,
                UnitOfMeasure = "Nos", IsActive = true
            };
            db.Items.Add(item);
            db.SaveChanges();
            itemId = item.Id;

            var order = new PurchaseOrder
            {
                OrderNumber = "PO-ANALYTICS-01", OrderDate = today, ExpectedDate = today.AddDays(-1),
                SupplierId = supplier.Id, SupplierCodeSnapshot = supplier.Code,
                SupplierNameSnapshot = supplier.Name, Status = "Ordered"
            };
            order.Lines.Add(new PurchaseOrderLine
            {
                ItemId = item.Id, ItemCodeSnapshot = item.Code, ItemNameSnapshot = item.Name,
                UnitOfMeasureSnapshot = item.UnitOfMeasure, OrderedQuantity = 10m, UnitCost = 25m
            });
            db.PurchaseOrders.Add(order);
            db.SaveChanges();

            var posted = new GoodsReceipt
            {
                ReceiptNumber = "GRN-ANALYTICS-POSTED", ReceiptDate = today,
                PurchaseOrderId = order.Id, PurchaseOrderNumberSnapshot = order.OrderNumber,
                SupplierId = supplier.Id, SupplierNameSnapshot = supplier.Name, Status = "Posted"
            };
            posted.Lines.Add(new GoodsReceiptLine
            {
                PurchaseOrderLineId = order.Lines.Single().Id, ItemId = item.Id,
                ItemCodeSnapshot = item.Code, ItemNameSnapshot = item.Name,
                UnitOfMeasureSnapshot = item.UnitOfMeasure, AcceptedQuantity = 2m, RejectedQuantity = 1m
            });

            var draft = new GoodsReceipt
            {
                ReceiptNumber = "GRN-ANALYTICS-DRAFT", ReceiptDate = today,
                PurchaseOrderId = order.Id, PurchaseOrderNumberSnapshot = order.OrderNumber,
                SupplierId = supplier.Id, SupplierNameSnapshot = supplier.Name, Status = "Draft"
            };
            draft.Lines.Add(new GoodsReceiptLine
            {
                PurchaseOrderLineId = order.Lines.Single().Id, ItemId = item.Id,
                ItemCodeSnapshot = item.Code, ItemNameSnapshot = item.Name,
                UnitOfMeasureSnapshot = item.UnitOfMeasure, AcceptedQuantity = 5m, RejectedQuantity = 2m
            });
            db.GoodsReceipts.AddRange(posted, draft);

            var draftOrder = new PurchaseOrder
            {
                OrderNumber = "PO-ANALYTICS-DRAFT", OrderDate = today,
                SupplierId = supplier.Id, SupplierCodeSnapshot = supplier.Code,
                SupplierNameSnapshot = supplier.Name, Status = "Draft"
            };
            draftOrder.Lines.Add(new PurchaseOrderLine
            {
                ItemId = item.Id, ItemCodeSnapshot = item.Code, ItemNameSnapshot = item.Name,
                UnitOfMeasureSnapshot = item.UnitOfMeasure, OrderedQuantity = 50m, UnitCost = 100m
            });
            db.PurchaseOrders.Add(draftOrder);
            db.SaveChanges();
        }

        var analytics = new ProcurementAnalyticsService(() => new UnitFlow360DbContext(options));
        var dashboard = analytics.GetDashboard(today);
        var supplierSummary = Assert.Single(analytics.GetSupplierSummary());
        var itemSummary = Assert.Single(analytics.GetItemPurchaseHistory());
        var overdue = Assert.Single(analytics.GetOverduePurchaseOrders(today));
        var month = analytics.GetMonthlySummary(today.Year)[today.Month - 1];

        Assert.Equal(8m, dashboard.TotalPendingQuantity);\n        Assert.Equal(250m, dashboard.CurrentMonthOrderedValue);
        Assert.Equal(2m, dashboard.CurrentMonthAcceptedQuantity);
        Assert.Equal(1m, dashboard.CurrentMonthRejectedQuantity);
        Assert.Equal(1, supplierSummary.PurchaseOrderCount);\n        Assert.Equal(10m, supplierSummary.OrderedQuantity);\n        Assert.Equal(2m, supplierSummary.AcceptedQuantity);
        Assert.Equal(8m, supplierSummary.PendingQuantity);
        Assert.Equal(10m, itemSummary.OrderedQuantity);\n        Assert.Equal(2m, itemSummary.AcceptedQuantity);
        Assert.Equal(1m, itemSummary.RejectedQuantity);
        Assert.Equal(8m, itemSummary.PendingQuantity);
        Assert.Equal(8m, overdue.PendingQuantity);
        Assert.Equal(1, month.PurchaseOrderCount);\n        Assert.Equal(250m, month.OrderedValue);\n        Assert.Equal(2m, month.AcceptedQuantity);
        Assert.Equal(1m, month.RejectedQuantity);
        Assert.True(itemSummary.ItemId == itemId);
    }
}
