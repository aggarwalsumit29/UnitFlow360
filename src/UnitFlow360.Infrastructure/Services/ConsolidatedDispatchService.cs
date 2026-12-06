using Microsoft.EntityFrameworkCore;
using UnitFlow360.Core.Entities;
using UnitFlow360.Infrastructure.Data;

namespace UnitFlow360.Infrastructure.Services;

public sealed record ConsolidatedDispatchLineRequest(int SalesOrderLineId, decimal Quantity);

public sealed class ConsolidatedDispatchService
{
    private readonly Func<UnitFlow360DbContext> _contextFactory;
    public ConsolidatedDispatchService() : this(DatabaseBootstrapper.CreateDbContext) { }
    public ConsolidatedDispatchService(Func<UnitFlow360DbContext> contextFactory) => _contextFactory = contextFactory ?? throw new ArgumentNullException(nameof(contextFactory));

 public string Create(DateTime dispatchDate,IEnumerable<ConsolidatedDispatchLineRequest> input,string? transporter=null,string? vehicle=null,string? lrNumber=null,string? notes=null)
 {
  var rows=input.ToList();
  if(rows.Count==0||rows.Any(x=>x.Quantity<=0||decimal.Round(x.Quantity,3)!=x.Quantity)) throw new InvalidOperationException("Enter positive dispatch quantities with at most 3 decimal places.");
  if(rows.GroupBy(x=>x.SalesOrderLineId).Any(g=>g.Count()>1)) throw new InvalidOperationException("A sales order line can appear only once in a dispatch.");
  using var db=_contextFactory();
  using var tx=db.Database.BeginTransaction();
  var ids=rows.Select(x=>x.SalesOrderLineId).ToList();
  var selected=db.SalesOrderLines.Include(x=>x.SalesOrder).ThenInclude(x=>x.Party).Where(x=>ids.Contains(x.Id)).ToList();
  if(selected.Count!=ids.Count) throw new InvalidOperationException("One or more selected order lines could not be found.");
  if(selected.Any(x=>x.SalesOrder!.Status is not ("Confirmed" or "PartiallyDispatched"))) throw new InvalidOperationException("Only confirmed or partially dispatched orders can be included.");
  var partyIds=selected.Select(x=>x.SalesOrder!.PartyId).Distinct().ToList();
  if(partyIds.Count!=1) throw new InvalidOperationException("A single dispatch document can contain orders for only one customer.");
  var party=selected[0].SalesOrder!.Party!;
  var shipped=db.DispatchLines.Where(x=>ids.Contains(x.SalesOrderLineId)).GroupBy(x=>x.SalesOrderLineId).Select(g=>new {Id=g.Key,Qty=g.Sum(x=>x.Quantity)}).ToDictionary(x=>x.Id,x=>x.Qty);
  foreach(var r in rows) { var line=selected.Single(x=>x.Id==r.SalesOrderLineId); var pending=line.Quantity-shipped.GetValueOrDefault(line.Id); if(r.Quantity>pending) throw new InvalidOperationException($"Dispatch exceeds pending quantity for {line.ItemCodeSnapshot}. Pending: {pending:0.###}."); }
  var qtyByItem=selected.Join(rows,x=>x.Id,x=>x.SalesOrderLineId,(line,req)=>new {line.ItemId,req.Quantity}).GroupBy(x=>x.ItemId).ToDictionary(g=>g.Key,g=>g.Sum(x=>x.Quantity));
  var itemIds=qtyByItem.Keys.ToList();
  var movements=db.StockMovementLines.Where(x=>itemIds.Contains(x.ItemId)).Select(x=>new {x.ItemId,x.Quantity,Type=x.StockMovement!.MovementType}).ToList();
  var currentOrderIds=selected.Select(x=>x.SalesOrderId).Distinct().ToList();
  var otherLines=db.SalesOrderLines.Where(x=>itemIds.Contains(x.ItemId)&&!ids.Contains(x.Id)&&(x.SalesOrder!.Status=="Confirmed"||x.SalesOrder.Status=="PartiallyDispatched")).Select(x=>new {x.Id,x.ItemId,x.Quantity}).ToList();
  var otherIds=otherLines.Select(x=>x.Id).ToList();
  var otherShipped=db.DispatchLines.Where(x=>otherIds.Contains(x.SalesOrderLineId)).GroupBy(x=>x.SalesOrderLineId).Select(g=>new {Id=g.Key,Qty=g.Sum(x=>x.Quantity)}).ToDictionary(x=>x.Id,x=>x.Qty);
  foreach(var (itemId,qty) in qtyByItem)
  {
   var onHand=movements.Where(x=>x.ItemId==itemId).Sum(x=>x.Type is "Opening" or "Receipt" or "Adjustment"?x.Quantity:x.Type is "Issue" or "AdjustmentOut"?-x.Quantity:0m);
   var reserved=otherLines.Where(x=>x.ItemId==itemId).Sum(x=>Math.Max(0m,x.Quantity-otherShipped.GetValueOrDefault(x.Id)));
   if(qty>onHand-reserved) throw new InvalidOperationException($"Insufficient unreserved stock for item ID {itemId}. Available: {Math.Max(0m,onHand-reserved):0.###}; requested: {qty:0.###}.");
  }
  var prefix=$"DSP-{dispatchDate:yyyy}-";
  var last=db.DispatchDocuments.Where(x=>x.DispatchNumber.StartsWith(prefix)).Select(x=>x.DispatchNumber).OrderByDescending(x=>x).FirstOrDefault();
  var seq=1;if(last is not null&&int.TryParse(last[prefix.Length..],out var n))seq=n+1;
  var number=prefix+seq.ToString("D6");
  var doc=new DispatchDocument {DispatchNumber=number,DispatchDate=dispatchDate.Date,PartyId=party.Id,PartyCodeSnapshot=party.Code,PartyNameSnapshot=party.Name,TransporterName=Clean(transporter)??party.TransporterName,VehicleNumber=Clean(vehicle),LrNumber=Clean(lrNumber),Notes=Clean(notes)};
  foreach(var r in rows){var l=selected.Single(x=>x.Id==r.SalesOrderLineId);doc.Lines.Add(new DispatchLine {SalesOrderLineId=l.Id,ItemId=l.ItemId,ItemCodeSnapshot=l.ItemCodeSnapshot,ItemNameSnapshot=l.ItemNameSnapshot,UnitOfMeasureSnapshot=l.UnitOfMeasureSnapshot,Quantity=r.Quantity});}
  db.DispatchDocuments.Add(doc);
  db.StockMovements.Add(new StockMovement {DocumentNumber=number,MovementType="Issue",MovementDate=dispatchDate.Date,Reference=string.Join(", ",selected.Select(x=>x.SalesOrder!.OrderNumber).Distinct()),Notes="Consolidated customer dispatch "+number,Lines=doc.Lines.GroupBy(x=>x.ItemId).Select(g=>{var l=g.First();return new StockMovementLine {ItemId=l.ItemId,ItemCodeSnapshot=l.ItemCodeSnapshot,ItemNameSnapshot=l.ItemNameSnapshot,UnitOfMeasureSnapshot=l.UnitOfMeasureSnapshot,Quantity=g.Sum(x=>x.Quantity)};}).ToList()});
  db.SaveChanges();
  foreach(var orderId in currentOrderIds){var order=db.SalesOrders.Include(x=>x.Lines).Single(x=>x.Id==orderId);var orderLineIds=order.Lines.Select(x=>x.Id).ToList();var totals=db.DispatchLines.Where(x=>orderLineIds.Contains(x.SalesOrderLineId)).ToList().Sum(x=>x.Quantity);order.Status=totals>=order.Lines.Sum(x=>x.Quantity)?"Dispatched":"PartiallyDispatched";order.UpdatedAtUtc=DateTime.UtcNow;}
  db.AuditEntries.Add(new AuditEntry {Action="Posted",EntityType="DispatchDocument",EntityKey=number,Details=$"Consolidated dispatch across {currentOrderIds.Count} orders"});
  db.SaveChanges();tx.Commit();return number;
 }
 private static string? Clean(string? x)=>string.IsNullOrWhiteSpace(x)?null:x.Trim();
}