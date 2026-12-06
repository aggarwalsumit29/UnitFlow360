using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using UnitFlow360.Core.Entities;
using UnitFlow360.Infrastructure.Data;
using Xunit;

namespace UnitFlow360.Tests;

public sealed class IntegratedOperationsMigrationTests
{
 [Fact]
 public async Task Integrated_operations_schema_migrates_and_persists_linked_documents()
 {
  await using var connection=new SqliteConnection("Data Source=:memory:");
  await connection.OpenAsync();
  var options=new DbContextOptionsBuilder<UnitFlow360DbContext>().UseSqlite(connection).Options;
  await using var db=new UnitFlow360DbContext(options);
  await db.Database.MigrateAsync();

  var category=new ItemCategory {Name="Test Category"};
  var party=new Party {Code="C-TEST",Name="Test Customer"};
  var supplier=new Supplier {Code="S-TEST",Name="Test Supplier",ExpectedLeadTimeDays=4};
  db.AddRange(category,party,supplier); await db.SaveChangesAsync();
  var item=new Item {Code="I-TEST",Name="Test Item",CategoryId=category.Id,UnitOfMeasure="Nos",PreferredSupplierId=supplier.Id};
  db.Items.Add(item); await db.SaveChangesAsync();

  var order=new SalesOrder {OrderNumber="SO-TEST-1",PartyId=party.Id,PartyCodeSnapshot=party.Code,PartyNameSnapshot=party.Name,OrderDate=DateTime.Today,Status="Confirmed"};
  order.Lines.Add(new SalesOrderLine {ItemId=item.Id,ItemCodeSnapshot=item.Code,ItemNameSnapshot=item.Name,UnitOfMeasureSnapshot=item.UnitOfMeasure,Quantity=10,UnitPrice=5});
  db.SalesOrders.Add(order); await db.SaveChangesAsync();

  var dispatch=new DispatchDocument {DispatchNumber="DSP-TEST-1",PartyId=party.Id,PartyCodeSnapshot=party.Code,PartyNameSnapshot=party.Name};
  dispatch.Lines.Add(new DispatchLine {SalesOrderLineId=order.Lines.Single().Id,ItemId=item.Id,ItemCodeSnapshot=item.Code,ItemNameSnapshot=item.Name,UnitOfMeasureSnapshot="Nos",Quantity=2});
  db.DispatchDocuments.Add(dispatch);

  var request=new PurchaseRequest {RequestNumber="PR-TEST-1"};
  request.Lines.Add(new PurchaseRequestLine {ItemId=item.Id,ItemCodeSnapshot=item.Code,ItemNameSnapshot=item.Name,UnitSnapshot="Nos",Quantity=8});
  db.PurchaseRequests.Add(request); await db.SaveChangesAsync();

  var quote=new SupplierQuotation {QuotationNumber="QT-TEST-1",PurchaseRequestId=request.Id,SupplierId=supplier.Id,SupplierNameSnapshot=supplier.Name};
  quote.Lines.Add(new SupplierQuotationLine {ItemId=item.Id,Quantity=8,UnitPrice=4,TaxPercent=5,FreightPerUnit=1});
  db.SupplierQuotations.Add(quote); await db.SaveChangesAsync();

  var po=new PurchaseOrder {PurchaseOrderNumber="PO-TEST-1",SupplierId=supplier.Id,SupplierCodeSnapshot=supplier.Code,SupplierNameSnapshot=supplier.Name};
  po.Lines.Add(new PurchaseOrderLine {ItemId=item.Id,ItemCodeSnapshot=item.Code,ItemNameSnapshot=item.Name,UnitSnapshot="Nos",OrderedQuantity=8,UnitPrice=4});
  db.PurchaseOrders.Add(po); await db.SaveChangesAsync();

  var grn=new GoodsReceipt {ReceiptNumber="GRN-TEST-1",PurchaseOrderId=po.Id};
  grn.Lines.Add(new GoodsReceiptLine {PurchaseOrderLineId=po.Lines.Single().Id,ItemId=item.Id,ReceivedQuantity=4,RejectedQuantity=1,Condition="Mixed"});
  db.GoodsReceipts.Add(grn);

  var packing=new PackingDocument {PackingNumber="PK-TEST-1",SalesOrderId=order.Id,PackageCount=1};
  packing.Lines.Add(new PackingLine {SalesOrderLineId=order.Lines.Single().Id,ItemId=item.Id,Quantity=2});
  db.PackingDocuments.Add(packing);

  var customerReturn=new CustomerReturn {ReturnNumber="RET-TEST-1",DispatchDocumentId=dispatch.Id,Reason="Test return"};
  customerReturn.Lines.Add(new CustomerReturnLine {DispatchLineId=dispatch.Lines.Single().Id,ItemId=item.Id,Quantity=1,Disposition="Usable"});
  db.CustomerReturns.Add(customerReturn);
  db.AuditEntries.Add(new AuditEntry {Action="Test",EntityType="Integration",EntityKey="TEST-1"});
  await db.SaveChangesAsync();

  Assert.Single(await db.PurchaseRequests.Include(x=>x.Lines).ToListAsync());
  Assert.Single(await db.SupplierQuotations.Include(x=>x.Lines).ToListAsync());
  Assert.Single(await db.PurchaseOrders.Include(x=>x.Lines).ToListAsync());
  Assert.Single(await db.GoodsReceipts.Include(x=>x.Lines).ToListAsync());
  Assert.Single(await db.PackingDocuments.Include(x=>x.Lines).ToListAsync());
  Assert.Single(await db.CustomerReturns.Include(x=>x.Lines).ToListAsync());
  Assert.Equal(supplier.Id,(await db.Items.SingleAsync()).PreferredSupplierId);
 }
}