using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using UnitFlow360.Core.Entities;
using UnitFlow360.Infrastructure.Data;
using UnitFlow360.Infrastructure.Services;
using Xunit;

namespace UnitFlow360.Tests;

public sealed class PurchaseRequestPersistenceTests
{
    [Fact]
    public void Approved_request_converts_once_to_purchase_order_with_requested_quantities()
    {
        using var connection = new SqliteConnection("Data Source=:memory:");
        connection.Open();
        var options = new DbContextOptionsBuilder<UnitFlow360DbContext>().UseSqlite(connection).Options;
        using (var setup = new UnitFlow360DbContext(options))
        {
            setup.Database.Migrate();
            var category = new ItemCategory { Name = "Purchase Request Test" };
            setup.ItemCategories.Add(category);
            setup.SaveChanges();
            setup.Items.Add(new Item { Code = "PR-TEST-01", Name = "Request Test Item", CategoryId = category.Id, UnitOfMeasure = "Nos" });
            setup.Suppliers.Add(new Supplier { Code = "PR-SUP-01", Name = "Request Test Supplier" });
            setup.SaveChanges();
        }

        using var serviceContext = new UnitFlow360DbContext(options);
        var item = serviceContext.Items.Single(x => x.Code == "PR-TEST-01");
        var supplier = serviceContext.Suppliers.Single(x => x.Code == "PR-SUP-01");
        var service = new ProcurementService(() => new UnitFlow360DbContext(options));
        var requestNo = service.CreatePurchaseRequest(DateTime.Today, DateTime.Today.AddDays(7),
            new[] { new PurchaseRequestLineInput(item.Id, 12.5m, "Production replenishment") });
        Assert.Equal("Draft", service.GetPurchaseRequest(requestNo)!.Status);
        service.SetPurchaseRequestStatus(requestNo, "Approved");

        var poNo = service.ConvertApprovedRequestToPurchaseOrder(requestNo, supplier.Id, DateTime.Today,
            DateTime.Today.AddDays(10), new[] { new PurchaseRequestCostInput(item.Id, 42.75m) });

        var request = service.GetPurchaseRequest(requestNo)!;
        Assert.Equal("Converted", request.Status);
        Assert.Equal(poNo, request.PurchaseOrderNumber);
        using var verify = new UnitFlow360DbContext(options);
        var po = verify.PurchaseOrders.Include(x => x.Lines).Single(x => x.OrderNumber == poNo);
        Assert.Equal(12.5m, Assert.Single(po.Lines).OrderedQuantity);
        Assert.Equal(42.75m, po.Lines.Single().UnitCost);
        Assert.Throws<InvalidOperationException>(() => service.ConvertApprovedRequestToPurchaseOrder(requestNo,
            supplier.Id, DateTime.Today, null, new[] { new PurchaseRequestCostInput(item.Id, 42.75m) }));
    }

    [Fact]
    public void Purchase_request_rejects_duplicate_items_and_invalid_quantities()
    {
        using var connection = new SqliteConnection("Data Source=:memory:");
        connection.Open();
        var options = new DbContextOptionsBuilder<UnitFlow360DbContext>().UseSqlite(connection).Options;
        using (var db = new UnitFlow360DbContext(options))
        {
            db.Database.Migrate();
            var category = new ItemCategory { Name = "Purchase Request Validation" };
            db.ItemCategories.Add(category);
            db.SaveChanges();
            db.Items.Add(new Item { Code = "PR-TEST-02", Name = "Validation Item", CategoryId = category.Id, UnitOfMeasure = "Nos" });
            db.SaveChanges();
        }
        using var lookup = new UnitFlow360DbContext(options);
        var itemId = lookup.Items.Single().Id;
        var service = new ProcurementService(() => new UnitFlow360DbContext(options));
        Assert.Throws<InvalidOperationException>(() => service.CreatePurchaseRequest(DateTime.Today, null,
            new[] { new PurchaseRequestLineInput(itemId, 1m), new PurchaseRequestLineInput(itemId, 2m) }));
        Assert.Throws<InvalidOperationException>(() => service.CreatePurchaseRequest(DateTime.Today, null,
            new[] { new PurchaseRequestLineInput(itemId, 0m) }));
    }
 
    [Fact]
    public void Draft_purchase_request_can_be_edited_but_approved_request_cannot()
    {
        using var connection = new SqliteConnection("Data Source=:memory:");
        connection.Open();
        var options = new DbContextOptionsBuilder<UnitFlow360DbContext>().UseSqlite(connection).Options;
        using (var db = new UnitFlow360DbContext(options))
        {
            db.Database.Migrate();
            var category = new ItemCategory { Name = "Purchase Request Edit Test" };
            db.ItemCategories.Add(category);
            db.SaveChanges();
            db.Items.AddRange(
                new Item { Code = "PR-EDIT-01", Name = "Edit Item One", CategoryId = category.Id, UnitOfMeasure = "Nos" },
                new Item { Code = "PR-EDIT-02", Name = "Edit Item Two", CategoryId = category.Id, UnitOfMeasure = "Nos" });
            db.SaveChanges();
        }

        using var lookup = new UnitFlow360DbContext(options);
        var items = lookup.Items.OrderBy(x => x.Code).ToList();
        var service = new ProcurementService(() => new UnitFlow360DbContext(options));
        var editor = new PurchaseRequestDraftService(() => new UnitFlow360DbContext(options));
        var requestNo = service.CreatePurchaseRequest(DateTime.Today, DateTime.Today.AddDays(5),
            new[] { new PurchaseRequestLineInput(items[0].Id, 5m, "Initial") });

        editor.UpdateDraft(requestNo, DateTime.Today, DateTime.Today.AddDays(8),
            new[] { new PurchaseRequestLineInput(items[1].Id, 12m, "Updated requirement") }, "Updated notes");

        var updated = service.GetPurchaseRequest(requestNo)!;
        Assert.Equal(DateTime.Today.AddDays(8), updated.RequiredByDate);
        Assert.Equal("Updated notes", updated.Notes);
        var line = Assert.Single(updated.Lines);
        Assert.Equal(items[1].Id, line.ItemId);
        Assert.Equal(12m, line.RequestedQuantity);
        Assert.Equal("Updated requirement", line.Purpose);

        service.SetPurchaseRequestStatus(requestNo, "Approved");
        Assert.Throws<InvalidOperationException>(() => editor.UpdateDraft(requestNo, DateTime.Today, null,
            new[] { new PurchaseRequestLineInput(items[0].Id, 1m) }));
    }

}
