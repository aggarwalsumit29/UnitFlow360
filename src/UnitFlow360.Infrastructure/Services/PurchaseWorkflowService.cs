using Microsoft.EntityFrameworkCore;
using UnitFlow360.Core.Entities;
using UnitFlow360.Infrastructure.Data;

namespace UnitFlow360.Infrastructure.Services;

public sealed record PurchaseRequestLineInput(int ItemId, decimal Quantity);
public sealed record QuotationLineInput(int ItemId, decimal Quantity, decimal UnitPrice, decimal TaxPercent = 0, decimal FreightPerUnit = 0);
public sealed record PurchaseOrderLineInput(int ItemId, decimal Quantity, decimal UnitPrice);
public sealed record GoodsReceiptLineInput(int PurchaseOrderLineId, decimal ReceivedQuantity, decimal RejectedQuantity = 0, string Condition = "Good", string? InspectionNotes = null);
public sealed record QuoteComparisonRow(int QuotationId, string QuotationNumber, string Supplier, decimal TotalBeforeTax, decimal Tax, decimal Freight, decimal Total, DateTime? ValidUntil);
public sealed record PurchaseRequestRegisterRow(string Number, DateTime Date, string Status, int Lines, decimal Requested, decimal Ordered);
public sealed record PurchaseOrderLineOption(int Id, string ItemCode, string ItemName, decimal Ordered, decimal Received, decimal Rejected, decimal Pending);
public sealed record PurchaseOrderRegisterRow(string Number, DateTime Date, string Supplier, string Status, int Lines, decimal Ordered, decimal Received, decimal Pending);

public sealed class PurchaseWorkflowService
{
    private readonly Func<UnitFlow360DbContext> _contextFactory;
    public PurchaseWorkflowService() : this(DatabaseBootstrapper.CreateDbContext) { }
    public PurchaseWorkflowService(Func<UnitFlow360DbContext> contextFactory) => _contextFactory = contextFactory ?? throw new ArgumentNullException(nameof(contextFactory));

 public string CreatePurchaseRequest(DateTime date, IEnumerable<PurchaseRequestLineInput> input, string? notes = null)
 {
  var rows=Validate(input.Select(x=>(x.ItemId,x.Quantity)));
  using var db=_contextFactory();
  var ids=rows.Select(x=>x.ItemId).ToList();
  var items=db.Items.Where(x=>ids.Contains(x.Id)&&x.IsActive).ToDictionary(x=>x.Id);
  if(items.Count!=ids.Count) throw new InvalidOperationException("A purchase request item is missing or inactive.");
  var number=NextNumber(db.PurchaseRequests.Select(x=>x.RequestNumber).ToList(),"PR",date);
  var doc=new PurchaseRequest { RequestNumber=number, RequestDate=date.Date, Notes=Clean(notes) };
  foreach(var r in rows) { var i=items[r.ItemId]; doc.Lines.Add(new PurchaseRequestLine { ItemId=i.Id,ItemCodeSnapshot=i.Code,ItemNameSnapshot=i.Name,UnitSnapshot=i.UnitOfMeasure,Quantity=r.Quantity }); }
  db.PurchaseRequests.Add(doc); db.SaveChanges(); Audit(db,"Created","PurchaseRequest",number,$"{rows.Count} lines"); db.SaveChanges(); return number;
 }

 public string RecordQuotation(string requestNumber,int supplierId,DateTime date,DateTime? validUntil,IEnumerable<QuotationLineInput> input,string? notes=null)
 {
  var rows=input.ToList();
  if(rows.Count==0) throw new InvalidOperationException("Enter at least one quoted item.");
  if(rows.Any(x=>x.Quantity<=0||x.UnitPrice<0||x.TaxPercent is <0 or >100||x.FreightPerUnit<0)) throw new InvalidOperationException("Quotation quantities and prices are invalid.");
  if(rows.GroupBy(x=>x.ItemId).Any(g=>g.Count()>1)) throw new InvalidOperationException("An item can appear only once in a quotation.");
  using var db=_contextFactory();
  var request=db.PurchaseRequests.Include(x=>x.Lines).SingleOrDefault(x=>x.RequestNumber==requestNumber.Trim())??throw new InvalidOperationException("Purchase request not found.");
  var supplier=db.Suppliers.SingleOrDefault(x=>x.Id==supplierId&&x.IsActive)??throw new InvalidOperationException("Select an active supplier.");
  var allowed=request.Lines.Select(x=>x.ItemId).ToHashSet();
  if(rows.Any(x=>!allowed.Contains(x.ItemId))) throw new InvalidOperationException("Quotation contains an item not present in the purchase request.");
  foreach(var r in rows) { var req=request.Lines.Single(x=>x.ItemId==r.ItemId); if(r.Quantity>req.Quantity) throw new InvalidOperationException($"Quoted quantity exceeds requested quantity for {req.ItemCodeSnapshot}."); }
  var items=db.Items.Where(x=>rows.Select(y=>y.ItemId).Contains(x.Id)).ToDictionary(x=>x.Id);
  var number=NextNumber(db.SupplierQuotations.Select(x=>x.QuotationNumber).ToList(),"QT",date);
  var quote=new SupplierQuotation { QuotationNumber=number,PurchaseRequestId=request.Id,SupplierId=supplier.Id,SupplierNameSnapshot=supplier.Name,QuotationDate=date.Date,ValidUntil=validUntil?.Date,Notes=Clean(notes) };
  foreach(var r in rows) quote.Lines.Add(new SupplierQuotationLine { ItemId=r.ItemId,Quantity=r.Quantity,UnitPrice=Money(r.UnitPrice),TaxPercent=Money(r.TaxPercent),FreightPerUnit=Money(r.FreightPerUnit) });
  db.SupplierQuotations.Add(quote); db.SaveChanges(); Audit(db,"Recorded","SupplierQuotation",number,$"Supplier {supplier.Name}"); db.SaveChanges(); return number;
 }

 public IReadOnlyList<QuoteComparisonRow> CompareQuotations(string requestNumber)
 {
  using var db=_contextFactory();
  var request=db.PurchaseRequests.SingleOrDefault(x=>x.RequestNumber==requestNumber.Trim())??throw new InvalidOperationException("Purchase request not found.");
  return db.SupplierQuotations.AsNoTracking().Include(x=>x.Lines).Where(x=>x.PurchaseRequestId==request.Id)
   .OrderBy(x=>x.QuotationDate).Select(x=>new QuoteComparisonRow(x.Id,x.QuotationNumber,x.SupplierNameSnapshot,
    x.Lines.Sum(l=>l.Quantity*l.UnitPrice),x.Lines.Sum(l=>l.Quantity*l.UnitPrice*l.TaxPercent/100m),
    x.Lines.Sum(l=>l.Quantity*l.FreightPerUnit),x.Lines.Sum(l=>l.Quantity*l.UnitPrice*(1+l.TaxPercent/100m)+l.Quantity*l.FreightPerUnit),x.ValidUntil)).AsEnumerable().OrderBy(x=>x.Total).ToList();
 }

 public string CreatePurchaseOrderFromQuotation(int quotationId,DateTime orderDate,DateTime? expectedDate)
 {
  using var db=_contextFactory();
  using var tx=db.Database.BeginTransaction();
  var q=db.SupplierQuotations.Include(x=>x.Lines).SingleOrDefault(x=>x.Id==quotationId)??throw new InvalidOperationException("Quotation not found.");
  if(q.Status!="Received") throw new InvalidOperationException("This quotation has already been used or is not available.");
  if(q.ValidUntil.HasValue&&q.ValidUntil.Value.Date<orderDate.Date) throw new InvalidOperationException("The quotation has expired.");
  var supplier=db.Suppliers.Single(x=>x.Id==q.SupplierId);
  var items=db.Items.Where(x=>q.Lines.Select(l=>l.ItemId).Contains(x.Id)).ToDictionary(x=>x.Id);
  var number=NextNumber(db.PurchaseOrders.Select(x=>x.PurchaseOrderNumber).ToList(),"PO",orderDate);
  var po=new PurchaseOrder { PurchaseOrderNumber=number,SupplierId=supplier.Id,SupplierCodeSnapshot=supplier.Code,SupplierNameSnapshot=supplier.Name,OrderDate=orderDate.Date,ExpectedDate=expectedDate?.Date };
  foreach(var l in q.Lines) { var i=items[l.ItemId]; po.Lines.Add(new PurchaseOrderLine { ItemId=i.Id,ItemCodeSnapshot=i.Code,ItemNameSnapshot=i.Name,UnitSnapshot=i.UnitOfMeasure,OrderedQuantity=l.Quantity,UnitPrice=l.UnitPrice }); }
  db.PurchaseOrders.Add(po); q.Status="Selected";
  var request=db.PurchaseRequests.Include(x=>x.Lines).Single(x=>x.Id==q.PurchaseRequestId);
  foreach(var pl in po.Lines) { var requestLine=request.Lines.Single(x=>x.ItemId==pl.ItemId); var remaining=requestLine.Quantity-requestLine.OrderedQuantity; if(pl.OrderedQuantity>remaining) throw new InvalidOperationException($"Purchase order quantity exceeds remaining requested quantity for {requestLine.ItemCodeSnapshot}. Remaining: {remaining:0.###}."); }
  foreach(var l in request.Lines) l.OrderedQuantity+=po.Lines.Where(p=>p.ItemId==l.ItemId).Sum(p=>p.OrderedQuantity);
  request.Status=request.Lines.All(x=>x.OrderedQuantity>=x.Quantity)?"Ordered":"PartiallyOrdered";
  db.SaveChanges(); Audit(db,"Created","PurchaseOrder",number,$"From quotation {q.QuotationNumber}"); db.SaveChanges(); tx.Commit(); return number;
 }

 public string CreatePurchaseOrder(int supplierId,DateTime orderDate,DateTime? expectedDate,IEnumerable<PurchaseOrderLineInput> input,string? notes=null)
 {
  var orderRows=input.ToList();
  var rows=Validate(orderRows.Select(x=>(x.ItemId,x.Quantity)));
  if(orderRows.Any(x=>x.UnitPrice<0)) throw new InvalidOperationException("Unit price cannot be negative.");
  using var db=_contextFactory();
  var supplier=db.Suppliers.SingleOrDefault(x=>x.Id==supplierId&&x.IsActive)??throw new InvalidOperationException("Select an active supplier.");
  var items=db.Items.Where(x=>rows.Select(y=>y.ItemId).Contains(x.Id)&&x.IsActive).ToDictionary(x=>x.Id);
  if(items.Count!=rows.Count) throw new InvalidOperationException("A purchase order item is missing or inactive.");
  var number=NextNumber(db.PurchaseOrders.Select(x=>x.PurchaseOrderNumber).ToList(),"PO",orderDate);
  var po=new PurchaseOrder { PurchaseOrderNumber=number,SupplierId=supplier.Id,SupplierCodeSnapshot=supplier.Code,SupplierNameSnapshot=supplier.Name,OrderDate=orderDate.Date,ExpectedDate=expectedDate?.Date,Notes=Clean(notes) };
  foreach(var r in rows) { var i=items[r.ItemId]; var price=orderRows.Single(x=>x.ItemId==r.ItemId).UnitPrice; po.Lines.Add(new PurchaseOrderLine { ItemId=i.Id,ItemCodeSnapshot=i.Code,ItemNameSnapshot=i.Name,UnitSnapshot=i.UnitOfMeasure,OrderedQuantity=r.Quantity,UnitPrice=Money(price) }); }
  db.PurchaseOrders.Add(po); db.SaveChanges(); Audit(db,"Created","PurchaseOrder",number,$"{rows.Count} lines"); db.SaveChanges(); return number;
 }

 public string ReceiveGoods(string purchaseOrderNumber,DateTime receiptDate,IEnumerable<GoodsReceiptLineInput> input,string? invoiceNumber=null,DateTime? invoiceDate=null,string? notes=null)
 {
  var rows=input.ToList();
  if(rows.Count==0) throw new InvalidOperationException("Enter at least one receipt line.");
  if(rows.Any(x=>x.ReceivedQuantity<=0||x.RejectedQuantity<0||x.RejectedQuantity>x.ReceivedQuantity||decimal.Round(x.ReceivedQuantity,3)!=x.ReceivedQuantity||decimal.Round(x.RejectedQuantity,3)!=x.RejectedQuantity)) throw new InvalidOperationException("Received/rejected quantities are invalid.");
  if(rows.GroupBy(x=>x.PurchaseOrderLineId).Any(g=>g.Count()>1)) throw new InvalidOperationException("A purchase order line can appear only once in a receipt.");
  using var db=_contextFactory();
  using var tx=db.Database.BeginTransaction();
  var po=db.PurchaseOrders.Include(x=>x.Lines).SingleOrDefault(x=>x.PurchaseOrderNumber==purchaseOrderNumber.Trim())??throw new InvalidOperationException("Purchase order not found.");
  if(po.Status is "Cancelled" or "Closed") throw new InvalidOperationException("This purchase order is not open for receipt.");
  var lines=po.Lines.ToDictionary(x=>x.Id);
  if(rows.Any(x=>!lines.ContainsKey(x.PurchaseOrderLineId))) throw new InvalidOperationException("A receipt line does not belong to this purchase order.");
  foreach(var r in rows) { var l=lines[r.PurchaseOrderLineId]; if(r.ReceivedQuantity>l.OrderedQuantity-l.ReceivedQuantity-l.RejectedQuantity) throw new InvalidOperationException($"Receipt exceeds pending quantity for {l.ItemCodeSnapshot}."); }
  var number=NextNumber(db.GoodsReceipts.Select(x=>x.ReceiptNumber).ToList(),"GRN",receiptDate);
  var grn=new GoodsReceipt { ReceiptNumber=number,PurchaseOrderId=po.Id,ReceiptDate=receiptDate.Date,SupplierInvoiceNumber=Clean(invoiceNumber),SupplierInvoiceDate=invoiceDate?.Date,Notes=Clean(notes) };
  foreach(var r in rows) { var l=lines[r.PurchaseOrderLineId]; grn.Lines.Add(new GoodsReceiptLine { PurchaseOrderLineId=l.Id,ItemId=l.ItemId,ReceivedQuantity=r.ReceivedQuantity,RejectedQuantity=r.RejectedQuantity,Condition=Clean(r.Condition)??"Good",InspectionNotes=Clean(r.InspectionNotes) }); l.ReceivedQuantity+=r.ReceivedQuantity-r.RejectedQuantity; l.RejectedQuantity+=r.RejectedQuantity; }
  db.GoodsReceipts.Add(grn);
  var stockLines=grn.Lines.Where(x=>x.ReceivedQuantity>x.RejectedQuantity).Select(x=>new {x.ItemId,Qty=x.ReceivedQuantity-x.RejectedQuantity}).ToList();
  if(stockLines.Count>0) db.StockMovements.Add(new StockMovement { DocumentNumber=number,MovementType="Receipt",MovementDate=receiptDate.Date,Reference=po.PurchaseOrderNumber,Notes="Goods receipt "+number,Lines=stockLines.Select(x=>{var i=db.Items.Single(y=>y.Id==x.ItemId);return new StockMovementLine {ItemId=i.Id,ItemCodeSnapshot=i.Code,ItemNameSnapshot=i.Name,UnitOfMeasureSnapshot=i.UnitOfMeasure,Quantity=x.Qty};}).ToList() });
  po.Status=po.Lines.All(x=>x.ReceivedQuantity+x.RejectedQuantity>=x.OrderedQuantity)?"Received":"PartiallyReceived";
  db.SaveChanges(); Audit(db,"Posted","GoodsReceipt",number,$"PO {po.PurchaseOrderNumber}"); db.SaveChanges(); tx.Commit(); return number;
 }

 public void ReverseGoodsReceipt(string receiptNumber,string reason)
 {
  if(string.IsNullOrWhiteSpace(reason)) throw new InvalidOperationException("Enter a reversal reason.");
  using var db=_contextFactory();
  using var tx=db.Database.BeginTransaction();
  var grn=db.GoodsReceipts.Include(x=>x.Lines).SingleOrDefault(x=>x.ReceiptNumber==receiptNumber.Trim())??throw new InvalidOperationException("Goods receipt not found.");
  if(grn.Status=="Reversed") throw new InvalidOperationException("This receipt has already been reversed.");
  var movement=db.StockMovements.Include(x=>x.Lines).SingleOrDefault(x=>x.DocumentNumber==receiptNumber);
  if(movement is not null) {
   foreach(var l in movement.Lines) {
    var used=db.StockMovementLines.Where(x=>x.ItemId==l.ItemId).Where(x=>x.StockMovement!.MovementDate>grn.ReceiptDate || (x.StockMovement.MovementDate==grn.ReceiptDate&&x.StockMovement.Id>movement.Id))
     .Any(x=>(x.StockMovement!.MovementType == "Issue" || x.StockMovement.MovementType == "AdjustmentOut"));
    if(used) throw new InvalidOperationException("Receipt cannot be reversed because later stock issues exist for one or more received items.");
   }
   var revNo=NextNumber(db.StockMovements.Select(x=>x.DocumentNumber).ToList(),"RV",DateTime.Today);
   db.StockMovements.Add(new StockMovement {DocumentNumber=revNo,MovementType="AdjustmentOut",MovementDate=DateTime.Today,Reference=receiptNumber,Notes="GRN reversal: "+reason.Trim(),Lines=movement.Lines.Select(x=>new StockMovementLine {ItemId=x.ItemId,ItemCodeSnapshot=x.ItemCodeSnapshot,ItemNameSnapshot=x.ItemNameSnapshot,UnitOfMeasureSnapshot=x.UnitOfMeasureSnapshot,Quantity=x.Quantity}).ToList()});
  }
  grn.Status="Reversed";
  var po=db.PurchaseOrders.Include(x=>x.Lines).Single(x=>x.Id==grn.PurchaseOrderId);
  foreach(var r in grn.Lines) { var l=po.Lines.Single(x=>x.Id==r.PurchaseOrderLineId); l.ReceivedQuantity-=r.ReceivedQuantity-r.RejectedQuantity; l.RejectedQuantity-=r.RejectedQuantity; }
  po.Status="PartiallyReceived";
  db.SaveChanges(); Audit(db,"Reversed","GoodsReceipt",receiptNumber,reason.Trim()); db.SaveChanges(); tx.Commit();
 }



 public sealed record PurchaseOrderPrintLine(string ItemCode,string ItemName,string Unit,decimal Quantity,decimal Received,decimal UnitPrice);
 public sealed record PurchaseOrderPrintDetails(string Number,DateTime Date,DateTime? ExpectedDate,string Supplier,string SupplierCode,string Notes,IReadOnlyList<PurchaseOrderPrintLine> Lines);
 public PurchaseOrderPrintDetails GetPurchaseOrderPrintDetails(string number)
 {
  using var db=_contextFactory();
  var po=db.PurchaseOrders.AsNoTracking().Include(x=>x.Lines).SingleOrDefault(x=>x.PurchaseOrderNumber==number.Trim())??throw new InvalidOperationException("Purchase order not found.");
  return new PurchaseOrderPrintDetails(po.PurchaseOrderNumber,po.OrderDate,po.ExpectedDate,po.SupplierNameSnapshot,po.SupplierCodeSnapshot,po.Notes??"",
   po.Lines.Select(x=>new PurchaseOrderPrintLine(x.ItemCodeSnapshot,x.ItemNameSnapshot,x.UnitSnapshot,x.OrderedQuantity,x.ReceivedQuantity+x.RejectedQuantity,x.UnitPrice)).ToList());
 }

 public IReadOnlyList<PurchaseRequestRegisterRow> GetPurchaseRequests(string? search=null)
 {
  using var db=_contextFactory();
  var q=db.PurchaseRequests.AsNoTracking().Include(x=>x.Lines).AsQueryable();
  if(!string.IsNullOrWhiteSpace(search)){var t=search.Trim().ToLowerInvariant();q=q.Where(x=>x.RequestNumber.ToLower().Contains(t)||x.Status.ToLower().Contains(t));}
  return q.OrderByDescending(x=>x.RequestDate).Select(x=>new PurchaseRequestRegisterRow(x.RequestNumber,x.RequestDate,x.Status,x.Lines.Count,x.Lines.Sum(l=>l.Quantity),x.Lines.Sum(l=>l.OrderedQuantity))).ToList();
 }
 public IReadOnlyList<PurchaseOrderLineOption> GetPurchaseOrderLines(string poNumber)
 {
  using var db=_contextFactory();
  var po=db.PurchaseOrders.Include(x=>x.Lines).SingleOrDefault(x=>x.PurchaseOrderNumber==poNumber.Trim())??throw new InvalidOperationException("Purchase order not found.");
  return po.Lines.Select(x=>new PurchaseOrderLineOption(x.Id,x.ItemCodeSnapshot,x.ItemNameSnapshot,x.OrderedQuantity,x.ReceivedQuantity,x.RejectedQuantity,x.OrderedQuantity-x.ReceivedQuantity-x.RejectedQuantity)).ToList();
 }

 public IReadOnlyList<PurchaseOrderRegisterRow> GetPurchaseOrders(string? search=null)
 {
  using var db=_contextFactory();
  var q=db.PurchaseOrders.AsNoTracking().Include(x=>x.Lines).AsQueryable();
  if(!string.IsNullOrWhiteSpace(search)){var t=search.Trim().ToLowerInvariant();q=q.Where(x=>x.PurchaseOrderNumber.ToLower().Contains(t)||x.SupplierNameSnapshot.ToLower().Contains(t));}
  return q.OrderByDescending(x=>x.OrderDate).Select(x=>new PurchaseOrderRegisterRow(x.PurchaseOrderNumber,x.OrderDate,x.SupplierNameSnapshot,x.Status,x.Lines.Count,x.Lines.Sum(l=>l.OrderedQuantity),x.Lines.Sum(l=>l.ReceivedQuantity+l.RejectedQuantity),x.Lines.Sum(l=>l.OrderedQuantity-l.ReceivedQuantity-l.RejectedQuantity))).ToList();
 }

 private static List<(int ItemId,decimal Quantity)> Validate(IEnumerable<(int ItemId,decimal Quantity)> input)
 {
  var rows=input.ToList(); if(rows.Count==0) throw new InvalidOperationException("Add at least one item.");
  if(rows.Any(x=>x.ItemId<=0||x.Quantity<=0||decimal.Round(x.Quantity,3)!=x.Quantity)) throw new InvalidOperationException("Quantities must be positive and have at most 3 decimal places.");
  if(rows.GroupBy(x=>x.ItemId).Any(g=>g.Count()>1)) throw new InvalidOperationException("An item can appear only once; combine its quantity.");
  return rows;
 }
 private static string NextNumber(List<string> numbers,string prefix,DateTime date)
 {
  var p=$"{prefix}-{date:yyyy}-"; var max=numbers.Where(x=>x.StartsWith(p,StringComparison.Ordinal)).Select(x=>int.TryParse(x[p.Length..],out var n)?n:0).DefaultIfEmpty(0).Max(); return p+(max+1).ToString("D6");
 }
 private static decimal Money(decimal x)=>decimal.Round(x,2,MidpointRounding.AwayFromZero);
 private static string? Clean(string? x)=>string.IsNullOrWhiteSpace(x)?null:x.Trim();
 private static void Audit(UnitFlow360DbContext db,string action,string type,string key,string details)=>db.AuditEntries.Add(new AuditEntry {Action=action,EntityType=type,EntityKey=key,Details=details});
}
