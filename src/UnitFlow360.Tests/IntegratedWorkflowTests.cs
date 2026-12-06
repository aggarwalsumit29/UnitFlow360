using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using UnitFlow360.Core.Entities;
using UnitFlow360.Infrastructure.Data;
using UnitFlow360.Infrastructure.Services;
using Xunit;

namespace UnitFlow360.Tests;

public sealed class IntegratedWorkflowTests
{
 private static (SqliteConnection Connection,Func<UnitFlow360DbContext> Factory,DbContextOptions<UnitFlow360DbContext> Options) CreateDatabase()
 {
  var connection=new SqliteConnection("Data Source=:memory:");
  connection.Open();
  var options=new DbContextOptionsBuilder<UnitFlow360DbContext>().UseSqlite(connection).Options;
  Func<UnitFlow360DbContext> factory=()=>new UnitFlow360DbContext(options);
  using(var db=factory()) db.Database.Migrate();
  return(connection,factory,options);
 }

 [Fact]
 public void Purchase_request_quote_po_and_partial_grn_update_stock_and_balances()
 {
  var setup=CreateDatabase();using var connection=setup.Connection;var factory=setup.Factory;
  int itemId,supplierId;
  using(var db=factory())
  {
   var category=new ItemCategory{Name="Raw Materials"};var supplier=new Supplier{Code="SUP-1",Name="Supplier One"};
   db.AddRange(category,supplier);db.SaveChanges();supplierId=supplier.Id;
   var item=new Item{Code="RM-1",Name="Raw Material",CategoryId=category.Id,UnitOfMeasure="Kg"};db.Items.Add(item);db.SaveChanges();itemId=item.Id;
  }
  var service=new PurchaseWorkflowService(factory);
  var request=service.CreatePurchaseRequest(DateTime.Today,new[]{new PurchaseRequestLineInput(itemId,10m)});
  var quote=service.RecordQuotation(request,supplierId,DateTime.Today,DateTime.Today.AddDays(7),new[]{new QuotationLineInput(itemId,10m,20m,5m,1m)});
  Assert.Single(service.CompareQuotations(request));
  var po=service.CreatePurchaseOrderFromQuotation(Assert.Single(service.CompareQuotations(request)).QuotationId,DateTime.Today,DateTime.Today.AddDays(3));
  var poLine=Assert.Single(service.GetPurchaseOrderLines(po));
  var grn=service.ReceiveGoods(po,DateTime.Today,new[]{new GoodsReceiptLineInput(poLine.Id,10m,1m,"Mixed","One unit rejected")});
  Assert.StartsWith("GRN-",grn);
  Assert.Equal(9m,new InventoryService(factory).GetOnHand(itemId));
  var register=Assert.Single(service.GetPurchaseOrders(po));
  Assert.Equal("Received",register.Status);
  Assert.Equal(0m,register.Pending);
 }

 [Fact]
 public void Consolidated_dispatch_and_usable_customer_return_post_stock_movements()
 {
  var setup=CreateDatabase();using var connection=setup.Connection;var factory=setup.Factory;
  int itemId,lineId,partyId;
  using(var db=factory())
  {
   var category=new ItemCategory{Name="Finished Goods"};var party=new Party{Code="C-1",Name="Customer One"};
   db.AddRange(category,party);db.SaveChanges();partyId=party.Id;
   var item=new Item{Code="FG-1",Name="Finished Item",CategoryId=category.Id,UnitOfMeasure="Nos"};db.Items.Add(item);db.SaveChanges();itemId=item.Id;
   db.StockMovements.Add(new StockMovement{DocumentNumber="OPEN-1",MovementType="Opening",MovementDate=DateTime.Today,Lines={new StockMovementLine{ItemId=item.Id,ItemCodeSnapshot=item.Code,ItemNameSnapshot=item.Name,UnitOfMeasureSnapshot="Nos",Quantity=20}}});
   var order=new SalesOrder{OrderNumber="SO-1",PartyId=party.Id,PartyCodeSnapshot=party.Code,PartyNameSnapshot=party.Name,OrderDate=DateTime.Today,Status="Confirmed"};
   order.Lines.Add(new SalesOrderLine{ItemId=item.Id,ItemCodeSnapshot=item.Code,ItemNameSnapshot=item.Name,UnitOfMeasureSnapshot="Nos",Quantity=10,UnitPrice=5});
   db.SalesOrders.Add(order);db.SaveChanges();lineId=order.Lines.Single().Id;
  }
  var dispatch=new ConsolidatedDispatchService(factory).Create(DateTime.Today,new[]{new ConsolidatedDispatchLineRequest(lineId,7m)});
  int dispatchLineId;
  using(var db=factory()) dispatchLineId=db.DispatchDocuments.Include(x=>x.Lines).Single(x=>x.DispatchNumber==dispatch).Lines.Single().Id;
  var returns=new FulfilmentWorkflowService(factory);
  var ret=returns.RecordCustomerReturn(dispatch,DateTime.Today,"Customer sent back two units",new[]{new ReturnLineInput(dispatchLineId,2m,"Usable")});
  Assert.StartsWith("RET-",ret);
  Assert.Equal(15m,new InventoryService(factory).GetOnHand(itemId));
  using(var db=factory())
  {
   var order=db.SalesOrders.Single(x=>x.OrderNumber=="SO-1");
   Assert.Equal("PartiallyDispatched",order.Status);
   Assert.Single(db.CustomerReturns.Include(x=>x.Lines).ToList());
   Assert.Equal(partyId,db.DispatchDocuments.Single(x=>x.DispatchNumber==dispatch).PartyId);
  }
 }

 [Fact]
 public void Confirming_new_order_reserves_stock_for_partially_dispatched_orders()
 {
  var setup=CreateDatabase();using var connection=setup.Connection;var factory=setup.Factory;
  int partyId,itemId;
  using(var db=factory())
  {
   var category=new ItemCategory{Name="Finished Goods"};var party=new Party{Code="C-2",Name="Customer Two"};
   db.AddRange(category,party);db.SaveChanges();partyId=party.Id;
   var item=new Item{Code="FG-2",Name="Reserved Item",CategoryId=category.Id,UnitOfMeasure="Nos"};db.Items.Add(item);db.SaveChanges();itemId=item.Id;
   db.StockMovements.Add(new StockMovement{DocumentNumber="OPEN-2",MovementType="Opening",MovementDate=DateTime.Today,Lines={new StockMovementLine{ItemId=item.Id,ItemCodeSnapshot=item.Code,ItemNameSnapshot=item.Name,UnitOfMeasureSnapshot="Nos",Quantity=10}}});
   var order=new SalesOrder{OrderNumber="SO-2",PartyId=party.Id,PartyCodeSnapshot=party.Code,PartyNameSnapshot=party.Name,OrderDate=DateTime.Today,Status="PartiallyDispatched"};
   order.Lines.Add(new SalesOrderLine{ItemId=item.Id,ItemCodeSnapshot=item.Code,ItemNameSnapshot=item.Name,UnitOfMeasureSnapshot="Nos",Quantity=10,UnitPrice=5});
   db.SalesOrders.Add(order);db.SaveChanges();
   var dispatch=new DispatchDocument{DispatchNumber="DSP-2026-000001",DispatchDate=DateTime.Today,PartyId=party.Id,PartyCodeSnapshot=party.Code,PartyNameSnapshot=party.Name};
   dispatch.Lines.Add(new DispatchLine{SalesOrderLineId=order.Lines.Single().Id,ItemId=item.Id,ItemCodeSnapshot=item.Code,ItemNameSnapshot=item.Name,UnitOfMeasureSnapshot="Nos",Quantity=8});
   db.DispatchDocuments.Add(dispatch);db.SaveChanges();
  }
  var orders=new SalesOrderService();
  var newOrder=orders.CreateDraft(partyId,DateTime.Today,null,null,new[]{new SalesOrderLine{ItemId=itemId,Quantity=9,UnitPrice=5}});
  Assert.Throws<InvalidOperationException>(()=>orders.Confirm(newOrder));
 }

 [Fact]
 public void Purchase_orders_from_multiple_quotes_cannot_exceed_request_quantity()
 {
  var setup=CreateDatabase();using var connection=setup.Connection;var factory=setup.Factory;
  int itemId,supplierId;
  using(var db=factory())
  {
   var category=new ItemCategory{Name="Raw Materials"};var supplier=new Supplier{Code="SUP-2",Name="Supplier Two"};
   db.AddRange(category,supplier);db.SaveChanges();supplierId=supplier.Id;
   var item=new Item{Code="RM-2",Name="Second Raw Material",CategoryId=category.Id,UnitOfMeasure="Kg"};db.Items.Add(item);db.SaveChanges();itemId=item.Id;
  }
  var service=new PurchaseWorkflowService(factory);
  var request=service.CreatePurchaseRequest(DateTime.Today,new[]{new PurchaseRequestLineInput(itemId,10m)});
  var first=service.RecordQuotation(request,supplierId,DateTime.Today,null,new[]{new QuotationLineInput(itemId,7m,10m)});
  var second=service.RecordQuotation(request,supplierId,DateTime.Today,null,new[]{new QuotationLineInput(itemId,7m,11m)});
  service.CreatePurchaseOrderFromQuotation(Assert.Single(service.CompareQuotations(request).Where(x=>x.QuotationNumber==first)).QuotationId,DateTime.Today,null);
  var secondId=Assert.Single(service.CompareQuotations(request).Where(x=>x.QuotationNumber==second)).QuotationId;
  Assert.Throws<InvalidOperationException>(()=>service.CreatePurchaseOrderFromQuotation(secondId,DateTime.Today,null));
 }
}
