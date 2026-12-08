using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using UnitFlow360.Core.Entities;
using UnitFlow360.Infrastructure.Data;
using UnitFlow360.Infrastructure.Services;
using Xunit;

namespace UnitFlow360.Tests;

public sealed class SupplierQuotationWorkflowTests
{
    [Fact]
    public void Selecting_quotation_creates_po_and_marks_quote_selected_atomically()
    {
        using var connection = new SqliteConnection("Data Source=:memory:");
        connection.Open();
        var options = new DbContextOptionsBuilder<UnitFlow360DbContext>().UseSqlite(connection).Options;
        int itemId;
        int supplierId;
        using (var setup = new UnitFlow360DbContext(options))
        {
            setup.Database.Migrate();
            var category = new ItemCategory { Name = "Quotation Workflow Test" };
            setup.ItemCategories.Add(category);
            setup.SaveChanges();
            var item = new Item { Code = "QT-WORK-01", Name = "Quotation Workflow Item", CategoryId = category.Id, UnitOfMeasure = "Nos" };
            var supplier = new Supplier { Code = "QT-SUP-01", Name = "Quotation Supplier" };
            setup.Items.Add(item);
            setup.Suppliers.Add(supplier);
            setup.SaveChanges();
            itemId = item.Id;
            supplierId = supplier.Id;
        }

        var procurement = new ProcurementService(() => new UnitFlow360DbContext(options));
        var requestNumber = procurement.CreatePurchaseRequest(DateTime.Today, DateTime.Today.AddDays(5),
            new[] { new PurchaseRequestLineInput(itemId, 2m, "Quotation test") });
        procurement.SetPurchaseRequestStatus(requestNumber, "Approved");
        var request = procurement.GetPurchaseRequest(requestNumber)!;
        var quotationService = new SupplierQuotationService(() => new UnitFlow360DbContext(options));
        var quotationNumber = quotationService.SaveQuotation(requestNumber, supplierId, DateTime.Today,
            DateTime.Today.AddDays(10), 4, 20m, 4m,
            new[] { new SupplierQuotationLineInput(Assert.Single(request.Lines).Id, 100m, 18m) });

        var comparison = Assert.Single(quotationService.CompareQuotations(requestNumber));
        Assert.Equal(260m, comparison.LandedTotal);

        Assert.Throws<InvalidOperationException>(() =>
            quotationService.SelectQuotationAndCreatePurchaseOrder(quotationNumber, DateTime.Today,
                DateTime.Today.AddDays(-1)));

        using (var afterFailure = new UnitFlow360DbContext(options))
        {
            var quote = afterFailure.SupplierQuotations.Single(x => x.QuotationNumber == quotationNumber);
            var requestAfterFailure = afterFailure.PurchaseRequests.Single(x => x.RequestNumber == requestNumber);
            Assert.Equal("Received", quote.Status);
            Assert.Equal("Approved", requestAfterFailure.Status);
            Assert.Empty(afterFailure.PurchaseOrders);
        }

        var poNumber = quotationService.SelectQuotationAndCreatePurchaseOrder(
            quotationNumber, DateTime.Today, DateTime.Today.AddDays(5));

        using var verify = new UnitFlow360DbContext(options);
        Assert.Equal("Selected", verify.SupplierQuotations.Single(x => x.QuotationNumber == quotationNumber).Status);
        var po = verify.PurchaseOrders.Include(x => x.Lines).Single(x => x.OrderNumber == poNumber);
        Assert.Equal(quotationNumber, po.SupplierReference);
        Assert.Equal(2m, Assert.Single(po.Lines).OrderedQuantity);
        Assert.Equal(100m, po.Lines.Single().UnitCost);
        Assert.Equal("Converted", verify.PurchaseRequests.Single(x => x.RequestNumber == requestNumber).Status);
    }
}
