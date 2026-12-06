using Microsoft.EntityFrameworkCore;
using UnitFlow360.Core.Entities;
using UnitFlow360.Infrastructure.Data;

namespace UnitFlow360.Infrastructure.Services;

public sealed record PackingLineInput(int SalesOrderLineId, decimal Quantity);
public sealed record ReturnLineInput(int DispatchLineId, decimal Quantity, string Disposition, string? InspectionNotes = null);
public sealed record PackingRegisterRow(string Number, DateTime Date, string OrderNumber, string Party, int Packages, int Lines, decimal Quantity, string Status);
public sealed record ReturnRegisterRow(string Number, DateTime Date, string DispatchNumber, string Reason, string Status, decimal Quantity);
public sealed record PackingPrintLine(string ItemCode, string ItemName, decimal Quantity);
public sealed record PackingPrintDetails(string PackingNumber, DateTime Date, string Party, string OrderNumber, int PackageCount, string Description, string Notes, IReadOnlyList<PackingPrintLine> Lines);
public sealed record DashboardSnapshot(int ActiveItems, decimal OnHand, decimal Reserved, decimal Available, int PendingOrders, int PendingPurchaseOrders, int RecentDispatches, int LowStockItems);

public sealed class FulfilmentWorkflowService
{
    private readonly Func<UnitFlow360DbContext> _contextFactory;
    public FulfilmentWorkflowService() : this(DatabaseBootstrapper.CreateDbContext) { }
    public FulfilmentWorkflowService(Func<UnitFlow360DbContext> contextFactory) => _contextFactory = contextFactory ?? throw new ArgumentNullException(nameof(contextFactory));

 public string CreatePacking(string orderNumber,DateTime date,IEnumerable<PackingLineInput> input,int packageCount,string? packageDescription=null,string? notes=null)
 {
  var rows=input.ToList();
  if(rows.Count==0||rows.Any(x=>x.Quantity<=0||decimal.Round(x.Quantity,3)!=x.Quantity)) throw new InvalidOperationException("Enter positive packing quantities with at most 3 decimal places.");
  if(rows.GroupBy(x=>x.SalesOrderLineId).Any(g=>g.Count()>1)) throw new InvalidOperationException("A sales order line can appear only once in a packing document.");
  if(packageCount<=0) throw new InvalidOperationException("Package count must be at least one.");
  using var db=_contextFactory();
  using var tx=db.Database.BeginTransaction();
  var order=db.SalesOrders.Include(x=>x.Lines).SingleOrDefault(x=>x.OrderNumber==orderNumber.Trim())??throw new InvalidOperationException("Sales order not found.");
  if(order.Status is not ("Confirmed" or "PartiallyDispatched")) throw new InvalidOperationException("Only confirmed orders can be packed.");
  var lines=order.Lines.ToDictionary(x=>x.Id);
  if(rows.Any(x=>!lines.ContainsKey(x.SalesOrderLineId))) throw new InvalidOperationException("A packing line does not belong to this order.");
  var ids=order.Lines.Select(x=>x.Id).ToList();
  var previouslyPacked=db.PackingLines.Where(x=>ids.Contains(x.SalesOrderLineId)).GroupBy(x=>x.SalesOrderLineId).Select(g=>new {Id=g.Key,Qty=g.Sum(x=>x.Quantity)}).ToDictionary(x=>x.Id,x=>x.Qty);
  var dispatched=db.DispatchLines.Where(x=>ids.Contains(x.SalesOrderLineId)).GroupBy(x=>x.SalesOrderLineId).Select(g=>new {Id=g.Key,Qty=g.Sum(x=>x.Quantity)}).ToDictionary(x=>x.Id,x=>x.Qty);
  foreach(var r in rows) { var pending=lines[r.SalesOrderLineId].Quantity-Math.Max(previouslyPacked.GetValueOrDefault(r.SalesOrderLineId),dispatched.GetValueOrDefault(r.SalesOrderLineId)); if(r.Quantity>pending) throw new InvalidOperationException($"Packing exceeds unfulfilled quantity for {lines[r.SalesOrderLineId].ItemCodeSnapshot}. Pending: {pending:0.###}."); }
  var number=NextNumber(db.PackingDocuments.Select(x=>x.PackingNumber).ToList(),"PK",date);
  var doc=new PackingDocument {PackingNumber=number,SalesOrderId=order.Id,PackingDate=date.Date,PackageCount=packageCount,PackageDescription=Clean(packageDescription),Notes=Clean(notes)};
  foreach(var r in rows) doc.Lines.Add(new PackingLine {SalesOrderLineId=r.SalesOrderLineId,ItemId=lines[r.SalesOrderLineId].ItemId,Quantity=r.Quantity});
  db.PackingDocuments.Add(doc); db.SaveChanges(); Audit(db,"Created","PackingDocument",number,$"Order {orderNumber}; packages {packageCount}"); db.SaveChanges(); tx.Commit(); return number;
 }

 public PackingPrintDetails GetPackingPrintDetails(string number)
 {
  using var db=_contextFactory();
  var doc=db.PackingDocuments.AsNoTracking().Include(x=>x.SalesOrder).Include(x=>x.Lines)
   .SingleOrDefault(x=>x.PackingNumber==number.Trim())??throw new InvalidOperationException("Packing document not found.");
  var lineIds=doc.Lines.Select(x=>x.SalesOrderLineId).ToHashSet();
  var orderLines=db.SalesOrderLines.AsNoTracking().Where(x=>lineIds.Contains(x.Id)).ToDictionary(x=>x.Id);
  var lines=doc.Lines.Select(x=>{
   var orderLine=orderLines[x.SalesOrderLineId];
   return new PackingPrintLine(orderLine.ItemCodeSnapshot,orderLine.ItemNameSnapshot,x.Quantity);
  }).ToList();
  return new PackingPrintDetails(doc.PackingNumber,doc.PackingDate,doc.SalesOrder?.PartyNameSnapshot??"",doc.SalesOrder?.OrderNumber??"",doc.PackageCount,doc.PackageDescription??"",doc.Notes??"",lines);
 }

 public IReadOnlyList<PackingRegisterRow> GetPackingRegister(string? search=null)
 {
  using var db=_contextFactory();
  var q=db.PackingDocuments.AsNoTracking().Include(x=>x.SalesOrder).Include(x=>x.Lines).AsQueryable();
  if(!string.IsNullOrWhiteSpace(search)){var t=search.Trim().ToLowerInvariant();q=q.Where(x=>x.PackingNumber.ToLower().Contains(t)||x.SalesOrder!.OrderNumber.ToLower().Contains(t)||x.SalesOrder.PartyNameSnapshot.ToLower().Contains(t));}
  return q.OrderByDescending(x=>x.PackingDate).Select(x=>new PackingRegisterRow(x.PackingNumber,x.PackingDate,x.SalesOrder!.OrderNumber,x.SalesOrder.PartyNameSnapshot,x.PackageCount,x.Lines.Count,x.Lines.Sum(l=>l.Quantity),x.Status)).ToList();
 }

 public string RecordCustomerReturn(string dispatchNumber,DateTime date,string reason,IEnumerable<ReturnLineInput> input,string? notes=null)
 {
  var rows=input.ToList();
  if(string.IsNullOrWhiteSpace(reason)) throw new InvalidOperationException("Enter a return reason.");
  if(rows.Count==0||rows.Any(x=>x.Quantity<=0||decimal.Round(x.Quantity,3)!=x.Quantity)) throw new InvalidOperationException("Enter positive returned quantities with at most 3 decimal places.");
  if(rows.GroupBy(x=>x.DispatchLineId).Any(g=>g.Count()>1)) throw new InvalidOperationException("A dispatch line can appear only once in a return.");
  if(rows.Any(x=>x.Disposition is not ("Usable" or "Damaged" or "Rejected"))) throw new InvalidOperationException("Choose Usable, Damaged or Rejected for every returned line.");
  using var db=_contextFactory();
  using var tx=db.Database.BeginTransaction();
  var dispatch=db.DispatchDocuments.Include(x=>x.Lines).SingleOrDefault(x=>x.DispatchNumber==dispatchNumber.Trim())??throw new InvalidOperationException("Dispatch document not found.");
  var lines=dispatch.Lines.ToDictionary(x=>x.Id);
  if(rows.Any(x=>!lines.ContainsKey(x.DispatchLineId))) throw new InvalidOperationException("A return line does not belong to this dispatch.");
  var ids=rows.Select(x=>x.DispatchLineId).ToList();
  var prior=db.CustomerReturnLines.Where(x=>ids.Contains(x.DispatchLineId)).GroupBy(x=>x.DispatchLineId).Select(g=>new {Id=g.Key,Qty=g.Sum(x=>x.Quantity)}).ToDictionary(x=>x.Id,x=>x.Qty);
  foreach(var r in rows) { var pending=lines[r.DispatchLineId].Quantity-prior.GetValueOrDefault(r.DispatchLineId); if(r.Quantity>pending) throw new InvalidOperationException($"Return exceeds dispatched quantity for {lines[r.DispatchLineId].ItemCodeSnapshot}. Remaining returnable: {pending:0.###}."); }
  var number=NextNumber(db.CustomerReturns.Select(x=>x.ReturnNumber).ToList(),"RET",date);
  var doc=new CustomerReturn {ReturnNumber=number,DispatchDocumentId=dispatch.Id,ReturnDate=date.Date,Reason=reason.Trim(),Notes=Clean(notes)};
  foreach(var r in rows) doc.Lines.Add(new CustomerReturnLine {DispatchLineId=r.DispatchLineId,ItemId=lines[r.DispatchLineId].ItemId,Quantity=r.Quantity,Disposition=r.Disposition,InspectionNotes=Clean(r.InspectionNotes)});
  db.CustomerReturns.Add(doc);
  var accepted=doc.Lines.Where(x=>x.Disposition=="Usable").ToList();
  if(accepted.Count>0) db.StockMovements.Add(new StockMovement {DocumentNumber=number,MovementType="Receipt",MovementDate=date.Date,Reference=dispatchNumber,Notes="Usable customer return "+number,Lines=accepted.Select(x=>{var l=lines[x.DispatchLineId];return new StockMovementLine {ItemId=x.ItemId,ItemCodeSnapshot=l.ItemCodeSnapshot,ItemNameSnapshot=l.ItemNameSnapshot,UnitOfMeasureSnapshot=l.UnitOfMeasureSnapshot,Quantity=x.Quantity};}).ToList()});
  db.SaveChanges(); Audit(db,"Recorded","CustomerReturn",number,$"Dispatch {dispatchNumber}; usable {accepted.Sum(x=>x.Quantity):0.###}"); db.SaveChanges(); tx.Commit(); return number;
 }

 public IReadOnlyList<ReturnRegisterRow> GetReturnRegister(string? search=null)
 {
  using var db=_contextFactory();
  var q=db.CustomerReturns.AsNoTracking().Include(x=>x.Lines).AsQueryable();
  if(!string.IsNullOrWhiteSpace(search)){var t=search.Trim().ToLowerInvariant();q=q.Where(x=>x.ReturnNumber.ToLower().Contains(t)||x.Reason.ToLower().Contains(t));}
  return q.OrderByDescending(x=>x.ReturnDate).Select(x=>new ReturnRegisterRow(x.ReturnNumber,x.ReturnDate,x.DispatchDocument!.DispatchNumber,x.Reason,x.Status,x.Lines.Sum(l=>l.Quantity))).ToList();
 }


 public IReadOnlyList<(int Id,string ItemCode,string ItemName,decimal Ordered,decimal Packed,decimal Dispatched,decimal Pending)> GetPackableOrderLines(string orderNumber)
 {
  using var db=_contextFactory();
  var order=db.SalesOrders.Include(x=>x.Lines).SingleOrDefault(x=>x.OrderNumber==orderNumber.Trim())??throw new InvalidOperationException("Sales order not found.");
  var ids=order.Lines.Select(x=>x.Id).ToList();
  var packed=db.PackingLines.Where(x=>ids.Contains(x.SalesOrderLineId)).GroupBy(x=>x.SalesOrderLineId).Select(g=>new {Id=g.Key,Qty=g.Sum(x=>x.Quantity)}).ToDictionary(x=>x.Id,x=>x.Qty);
  var shipped=db.DispatchLines.Where(x=>ids.Contains(x.SalesOrderLineId)).GroupBy(x=>x.SalesOrderLineId).Select(g=>new {Id=g.Key,Qty=g.Sum(x=>x.Quantity)}).ToDictionary(x=>x.Id,x=>x.Qty);
  return order.Lines.Select(x=>(x.Id,x.ItemCodeSnapshot,x.ItemNameSnapshot,x.Quantity,packed.GetValueOrDefault(x.Id),shipped.GetValueOrDefault(x.Id),x.Quantity-Math.Max(packed.GetValueOrDefault(x.Id),shipped.GetValueOrDefault(x.Id)))).ToList();
 }
 public IReadOnlyList<(int Id,string ItemCode,string ItemName,decimal Dispatched,decimal Returned)> GetReturnableDispatchLines(string dispatchNumber)
 {
  using var db=_contextFactory();
  var doc=db.DispatchDocuments.Include(x=>x.Lines).SingleOrDefault(x=>x.DispatchNumber==dispatchNumber.Trim())??throw new InvalidOperationException("Dispatch document not found.");
  var ids=doc.Lines.Select(x=>x.Id).ToList();
  var returned=db.CustomerReturnLines.Where(x=>ids.Contains(x.DispatchLineId)).GroupBy(x=>x.DispatchLineId).Select(g=>new {Id=g.Key,Qty=g.Sum(x=>x.Quantity)}).ToDictionary(x=>x.Id,x=>x.Qty);
  return doc.Lines.Select(x=>(x.Id,x.ItemCodeSnapshot,x.ItemNameSnapshot,x.Quantity,returned.GetValueOrDefault(x.Id))).ToList();
 }

 public DashboardSnapshot GetDashboard()
 {
  using var db=_contextFactory();
  var active=db.Items.AsNoTracking().Where(x=>x.IsActive).ToList();
  var movements=db.StockMovementLines.AsNoTracking().Select(x=>new {x.ItemId,x.Quantity,Type=x.StockMovement!.MovementType}).ToList();
  var activeIds=active.Select(x=>x.Id).ToList();
  var onHand=movements.Where(x=>activeIds.Contains(x.ItemId)).Sum(x=>x.Type is "Opening" or "Receipt" or "Adjustment"?x.Quantity:x.Type is "Issue" or "AdjustmentOut"?-x.Quantity:0m);
  var orderLines=db.SalesOrderLines.AsNoTracking().Where(x=>activeIds.Contains(x.ItemId)&&(x.SalesOrder!.Status=="Confirmed"||x.SalesOrder.Status=="PartiallyDispatched")).Select(x=>new {x.Id,x.ItemId,x.Quantity}).ToList();
  var ids=orderLines.Select(x=>x.Id).ToList();
  var shipped=db.DispatchLines.AsNoTracking().Where(x=>ids.Contains(x.SalesOrderLineId)).GroupBy(x=>x.SalesOrderLineId).Select(g=>new {Id=g.Key,Qty=g.Sum(x=>x.Quantity)}).ToDictionary(x=>x.Id,x=>x.Qty);
  var reserved=orderLines.Sum(x=>x.Quantity-shipped.GetValueOrDefault(x.Id));
  var low=active.Count(i=>i.ReorderLevel>0&&movements.Where(m=>m.ItemId==i.Id).Sum(m=>m.Type is "Opening" or "Receipt" or "Adjustment"?m.Quantity:m.Type is "Issue" or "AdjustmentOut"?-m.Quantity:0m)-orderLines.Where(o=>o.ItemId==i.Id).Sum(o=>o.Quantity-shipped.GetValueOrDefault(o.Id))<=i.ReorderLevel);
  return new DashboardSnapshot(active.Count,onHand,reserved,onHand-reserved,db.SalesOrders.Count(x=>x.Status=="Confirmed"||x.Status=="PartiallyDispatched"),db.PurchaseOrders.Count(x=>x.Status=="Open"||x.Status=="PartiallyReceived"),db.DispatchDocuments.Count(x=>x.DispatchDate>=DateTime.Today.AddDays(-7)),low);
 }

 private static string NextNumber(List<string> values,string prefix,DateTime date){var p=$"{prefix}-{date:yyyy}-";var n=values.Where(x=>x.StartsWith(p,StringComparison.Ordinal)).Select(x=>int.TryParse(x[p.Length..],out var v)?v:0).DefaultIfEmpty(0).Max();return p+(n+1).ToString("D6");}
 private static string? Clean(string? x)=>string.IsNullOrWhiteSpace(x)?null:x.Trim();
 private static void Audit(UnitFlow360DbContext db,string action,string type,string key,string details)=>db.AuditEntries.Add(new AuditEntry {Action=action,EntityType=type,EntityKey=key,Details=details});
}
