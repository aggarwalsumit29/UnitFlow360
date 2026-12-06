using Microsoft.EntityFrameworkCore;
using UnitFlow360.Core.Entities;
using UnitFlow360.Infrastructure.Data;

namespace UnitFlow360.Infrastructure.Services;

public sealed record DispatchableOrderRow(string OrderNumber, DateTime OrderDate, string PartyName, string Status, int LineCount, decimal OrderedQuantity, decimal DispatchedQuantity, decimal PendingQuantity);
public sealed record DispatchableLineRow(int SalesOrderLineId, int ItemId, string ItemCode, string ItemName, string Unit, decimal Ordered, decimal Dispatched, decimal Pending, decimal UnitPrice);
public sealed record DispatchPrintDetails(string DispatchNumber,DateTime DispatchDate,string Party,string Transporter,string Vehicle,string LrNumber,string Notes,IReadOnlyList<DispatchPrintLine> Lines);\npublic sealed record DispatchPrintLine(string ItemCode,string ItemName,string Unit,decimal Quantity,string OrderNumber);\npublic sealed record DispatchOrderHistoryRow(string DispatchNumber, DateTime DispatchDate, string ItemCode, string ItemName, decimal Quantity, decimal OrderedQuantity, decimal RemainingQuantity);
public sealed record DispatchRegisterRow(string DispatchNumber, DateTime DispatchDate, string PartyCode, string PartyName, string Transporter, string VehicleNumber, string LrNumber, int LineCount, decimal TotalQuantity, string Status);
public sealed record DispatchLineRequest(int SalesOrderLineId, decimal Quantity);

public sealed class DispatchService
{
    public IReadOnlyList<DispatchableOrderRow> GetDispatchableOrders(string? search = null)
    {
        using var db = DatabaseBootstrapper.CreateDbContext();
        var query = db.SalesOrders.AsNoTracking().Include(x => x.Lines)
            .Where(x => x.Status == "Confirmed" || x.Status == "PartiallyDispatched");
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLowerInvariant();
            query = query.Where(x => x.OrderNumber.ToLower().Contains(term) || x.PartyNameSnapshot.ToLower().Contains(term));
        }
        var orders = query.OrderBy(x => x.RequiredByDate).ThenBy(x => x.OrderDate).ToList();
        var dispatched = db.DispatchLines.AsNoTracking().Select(x => new { x.SalesOrderLineId, x.Quantity })
            .ToList().GroupBy(x => x.SalesOrderLineId).ToDictionary(g => g.Key, g => g.Sum(x => x.Quantity));
        return orders.Select(o =>
        {
            var ordered = o.Lines.Sum(l => l.Quantity);
            var done = o.Lines.Sum(l => dispatched.GetValueOrDefault(l.Id));
            return new DispatchableOrderRow(o.OrderNumber, o.OrderDate, o.PartyNameSnapshot, o.Status,
                o.Lines.Count, ordered, done, ordered - done);
        }).Where(x => x.PendingQuantity > 0).ToList();
    }

    public IReadOnlyList<DispatchableLineRow> GetOrderLines(string orderNumber)
    {
        if (string.IsNullOrWhiteSpace(orderNumber)) return Array.Empty<DispatchableLineRow>();
        using var db = DatabaseBootstrapper.CreateDbContext();
        var order = db.SalesOrders.AsNoTracking().Include(x => x.Lines)
            .SingleOrDefault(x => x.OrderNumber == orderNumber.Trim())
            ?? throw new InvalidOperationException("Sales order not found.");
        if (order.Status is not ("Confirmed" or "PartiallyDispatched"))
            throw new InvalidOperationException("Only confirmed orders can be dispatched.");
        var ids = order.Lines.Select(x => x.Id).ToList();
        var shipped = db.DispatchLines.AsNoTracking().Where(x => ids.Contains(x.SalesOrderLineId))
            .GroupBy(x => x.SalesOrderLineId).Select(g => new { Id = g.Key, Qty = g.Sum(x => x.Quantity) })
            .ToDictionary(x => x.Id, x => x.Qty);
        return order.Lines.OrderBy(x => x.Id).Select(x => new DispatchableLineRow(
            x.Id, x.ItemId, x.ItemCodeSnapshot, x.ItemNameSnapshot, x.UnitOfMeasureSnapshot,
            x.Quantity, shipped.GetValueOrDefault(x.Id), x.Quantity - shipped.GetValueOrDefault(x.Id), x.UnitPrice)).ToList();
    }

    public string CreateDispatch(string orderNumber, DateTime dispatchDate,
        IEnumerable<DispatchLineRequest> requestedLines, string? transporter = null,
        string? vehicleNumber = null, string? lrNumber = null, string? notes = null)
    {
        ArgumentNullException.ThrowIfNull(requestedLines);
        if (string.IsNullOrWhiteSpace(orderNumber)) throw new InvalidOperationException("Select a sales order.");
        var lines = requestedLines.ToList();
        if (lines.Count == 0) throw new InvalidOperationException("Enter at least one dispatch quantity.");
        if (lines.Any(x => x.Quantity <= 0 || decimal.Round(x.Quantity, 3) != x.Quantity))
            throw new InvalidOperationException("Dispatch quantities must be positive and have no more than 3 decimal places.");
        if (lines.GroupBy(x => x.SalesOrderLineId).Any(g => g.Count() > 1))
            throw new InvalidOperationException("A sales order line can appear only once in a dispatch.");

        using var db = DatabaseBootstrapper.CreateDbContext();
        using var tx = db.Database.BeginTransaction();
        var order = db.SalesOrders.Include(x => x.Lines).SingleOrDefault(x => x.OrderNumber == orderNumber.Trim())
            ?? throw new InvalidOperationException("Sales order not found.");
        if (order.Status is not ("Confirmed" or "PartiallyDispatched"))
            throw new InvalidOperationException("Only confirmed orders can be dispatched.");
        var orderLines = order.Lines.ToDictionary(x => x.Id);
        var requestedIds = lines.Select(x => x.SalesOrderLineId).ToList();
        if (requestedIds.Any(id => !orderLines.ContainsKey(id)))
            throw new InvalidOperationException("A selected line does not belong to this sales order.");
        var shipped = db.DispatchLines.Where(x => requestedIds.Contains(x.SalesOrderLineId))
            .GroupBy(x => x.SalesOrderLineId).Select(g => new { Id = g.Key, Qty = g.Sum(x => x.Quantity) })
            .ToDictionary(x => x.Id, x => x.Qty);
        foreach (var line in lines)
        {
            var pending = orderLines[line.SalesOrderLineId].Quantity - shipped.GetValueOrDefault(line.SalesOrderLineId);
            if (line.Quantity > pending)
                throw new InvalidOperationException($"Dispatch quantity exceeds pending quantity for {orderLines[line.SalesOrderLineId].ItemCodeSnapshot}. Pending: {pending:0.###}.");
        }

        var prefix = $"DSP-{dispatchDate:yyyy}-";
        var last = db.DispatchDocuments.Where(x => x.DispatchNumber.StartsWith(prefix))
            .Select(x => x.DispatchNumber).OrderByDescending(x => x).FirstOrDefault();
        var seq = 1;
        if (last is not null && int.TryParse(last[prefix.Length..], out var n)) seq = n + 1;
        var number = prefix + seq.ToString("D6");
        var dispatch = new DispatchDocument
        {
            DispatchNumber = number, DispatchDate = dispatchDate.Date, PartyId = order.PartyId,
            PartyCodeSnapshot = order.PartyCodeSnapshot, PartyNameSnapshot = order.PartyNameSnapshot,
            TransporterName = Clean(transporter), VehicleNumber = Clean(vehicleNumber),
            LrNumber = Clean(lrNumber), Notes = Clean(notes), Status = "Posted"
        };
        foreach (var request in lines)
        {
            var source = orderLines[request.SalesOrderLineId];
            dispatch.Lines.Add(new DispatchLine
            {
                SalesOrderLineId = source.Id, ItemId = source.ItemId,
                ItemCodeSnapshot = source.ItemCodeSnapshot, ItemNameSnapshot = source.ItemNameSnapshot,
                UnitOfMeasureSnapshot = source.UnitOfMeasureSnapshot, Quantity = request.Quantity
            });
        }
        db.DispatchDocuments.Add(dispatch);
        db.SaveChanges();

        var movement = new StockMovement
        {
            DocumentNumber = number, MovementType = "Issue", MovementDate = dispatchDate.Date,
            Reference = order.OrderNumber, Notes = "Customer dispatch " + number,
            Lines = dispatch.Lines.Select(x => new StockMovementLine
            {
                ItemId = x.ItemId, ItemCodeSnapshot = x.ItemCodeSnapshot,
                ItemNameSnapshot = x.ItemNameSnapshot, UnitOfMeasureSnapshot = x.UnitOfMeasureSnapshot,
                Quantity = x.Quantity
            }).ToList()
        };
        db.StockMovements.Add(movement);
        var totalByItem = dispatch.Lines.GroupBy(x => x.ItemId).ToDictionary(g => g.Key, g => g.Sum(x => x.Quantity));
        var onHandLines = db.StockMovementLines.Where(x => totalByItem.Keys.Contains(x.ItemId))
            .Select(x => new { x.ItemId, x.Quantity, Type = x.StockMovement!.MovementType }).ToList();
        foreach (var (itemId, qty) in totalByItem)
        {
            var onHand = onHandLines.Where(x => x.ItemId == itemId).Sum(x =>
                x.Type is "Opening" or "Receipt" or "Adjustment" ? x.Quantity :
                x.Type is "Issue" or "AdjustmentOut" ? -x.Quantity : 0m);
            if (qty > onHand) throw new InvalidOperationException("Dispatch quantity exceeds physical stock on hand.");

            // Preserve quantities committed to every other confirmed/partially dispatched order.
            // The current order may consume its own reservation, but must not take another
            // customer's reserved stock even when physical on-hand is sufficient.
            var currentOrderLineIds = order.Lines.Select(x => x.Id).ToList();
            var otherOrderLines = db.SalesOrderLines.AsNoTracking()
                .Where(x => x.ItemId == itemId
                    && !currentOrderLineIds.Contains(x.Id)
                    && (x.SalesOrder!.Status == "Confirmed" || x.SalesOrder.Status == "PartiallyDispatched"))
                .Select(x => new { x.Id, x.Quantity }).ToList();
            var otherLineIds = otherOrderLines.Select(x => x.Id).ToList();
            var otherDispatched = db.DispatchLines.AsNoTracking()
                .Where(x => otherLineIds.Contains(x.SalesOrderLineId))
                .GroupBy(x => x.SalesOrderLineId)
                .Select(g => new { Id = g.Key, Quantity = g.Sum(line => line.Quantity) })
                .ToDictionary(x => x.Id, x => x.Quantity);
            var reservedForOthers = otherOrderLines.Sum(x =>
                Math.Max(0m, x.Quantity - otherDispatched.GetValueOrDefault(x.Id)));
            var availableToThisOrder = onHand - reservedForOthers;
            if (qty > availableToThisOrder)
                throw new InvalidOperationException(
                    $"Dispatch would consume stock reserved for another customer. Available after other orders' reservations: {Math.Max(0m, availableToThisOrder):0.###}; requested: {qty:0.###}.");
        }
        var allOrderLineIds = order.Lines.Select(x => x.Id).ToList();
        var totalDispatched = db.DispatchLines.Where(x => allOrderLineIds.Contains(x.SalesOrderLineId))
            .ToList().Sum(x => x.Quantity);
        var totalOrdered = order.Lines.Sum(x => x.Quantity);
        order.Status = totalDispatched >= totalOrdered ? "Dispatched" : "PartiallyDispatched";
        order.UpdatedAtUtc = DateTime.UtcNow;
        db.AuditEntries.Add(new AuditEntry { Action = "Posted", EntityType = "DispatchDocument", EntityKey = number, Details = $"Sales order {order.OrderNumber}; quantity {lines.Sum(x => x.Quantity):0.###}" });
        db.SaveChanges();
        tx.Commit();
        return number;
    }

    public IReadOnlyList<DispatchRegisterRow> GetRegister(string? search = null, DateTime? fromDate = null, DateTime? toDate = null, string? party = null, string? transporter = null, string? status = null)
    {
        using var db = DatabaseBootstrapper.CreateDbContext();
        var q = db.DispatchDocuments.AsNoTracking().Include(x => x.Lines).AsQueryable();
        if (fromDate.HasValue) q = q.Where(x => x.DispatchDate >= fromDate.Value.Date);
        if (toDate.HasValue) q = q.Where(x => x.DispatchDate < toDate.Value.Date.AddDays(1));
        if (!string.IsNullOrWhiteSpace(party)) q = q.Where(x => x.PartyNameSnapshot.ToLower().Contains(party.Trim().ToLower()));
        if (!string.IsNullOrWhiteSpace(transporter)) q = q.Where(x => (x.TransporterName ?? "").ToLower().Contains(transporter.Trim().ToLower()));
        if (!string.IsNullOrWhiteSpace(status) && status != "All") q = q.Where(x => x.Status == status);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var t = search.Trim().ToLowerInvariant();
            q = q.Where(x => x.DispatchNumber.ToLower().Contains(t) || x.PartyNameSnapshot.ToLower().Contains(t)
                || (x.LrNumber ?? "").ToLower().Contains(t) || (x.VehicleNumber ?? "").ToLower().Contains(t));
        }
        return q.OrderByDescending(x => x.DispatchDate).ThenByDescending(x => x.Id)
            .Select(x => new DispatchRegisterRow(x.DispatchNumber, x.DispatchDate, x.PartyCodeSnapshot,
                x.PartyNameSnapshot, x.TransporterName ?? "", x.VehicleNumber ?? "", x.LrNumber ?? "",
                x.Lines.Count, x.Lines.Sum(l => l.Quantity), x.Status)).ToList();
    }



    public DispatchPrintDetails GetPrintDetails(string dispatchNumber)
    {
        using var db = DatabaseBootstrapper.CreateDbContext();
        var doc = db.DispatchDocuments.AsNoTracking().Include(x => x.Lines).SingleOrDefault(x => x.DispatchNumber == dispatchNumber.Trim())
            ?? throw new InvalidOperationException("Dispatch document not found.");
        var ids = doc.Lines.Select(x => x.SalesOrderLineId).ToList();
        var orderNumbers = db.SalesOrderLines.AsNoTracking().Where(x => ids.Contains(x.Id))
            .Select(x => new { x.Id, Order = x.SalesOrder!.OrderNumber }).ToDictionary(x => x.Id, x => x.Order);
        return new DispatchPrintDetails(doc.DispatchNumber,doc.DispatchDate,doc.PartyNameSnapshot,
            doc.TransporterName??"",doc.VehicleNumber??"",doc.LrNumber??"",doc.Notes??"",
            doc.Lines.Select(x=>new DispatchPrintLine(x.ItemCodeSnapshot,x.ItemNameSnapshot,x.UnitOfMeasureSnapshot,x.Quantity,orderNumbers.GetValueOrDefault(x.SalesOrderLineId)??"")).ToList());
    }

    public IReadOnlyList<DispatchOrderHistoryRow> GetOrderDispatchHistory(string orderNumber)
    {
        if (string.IsNullOrWhiteSpace(orderNumber)) return Array.Empty<DispatchOrderHistoryRow>();
        using var db = DatabaseBootstrapper.CreateDbContext();
        var order = db.SalesOrders.AsNoTracking().Include(x => x.Lines)
            .SingleOrDefault(x => x.OrderNumber == orderNumber.Trim())
            ?? throw new InvalidOperationException("Sales order not found.");
        var ids = order.Lines.Select(x => x.Id).ToList();
        var rows = db.DispatchLines.AsNoTracking().Include(x => x.DispatchDocument)
            .Where(x => ids.Contains(x.SalesOrderLineId))
            .OrderBy(x => x.DispatchDocument!.DispatchDate).ThenBy(x => x.Id)
            .Select(x => new { x.DispatchDocument!.DispatchNumber, x.DispatchDocument.DispatchDate,
                x.ItemCodeSnapshot, x.ItemNameSnapshot, x.Quantity, x.SalesOrderLineId })
            .ToList();
        var ordered = order.Lines.ToDictionary(x => x.Id, x => x.Quantity);
        var running = new Dictionary<int, decimal>();
        var history = new List<DispatchOrderHistoryRow>();
        foreach (var row in rows)
        {
            var cumulative = running.GetValueOrDefault(row.SalesOrderLineId) + row.Quantity;
            running[row.SalesOrderLineId] = cumulative;
            history.Add(new DispatchOrderHistoryRow(row.DispatchNumber, row.DispatchDate,
                row.ItemCodeSnapshot, row.ItemNameSnapshot, row.Quantity, ordered[row.SalesOrderLineId],
                Math.Max(0m, ordered[row.SalesOrderLineId] - cumulative)));
        }
        return history;
    }

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}