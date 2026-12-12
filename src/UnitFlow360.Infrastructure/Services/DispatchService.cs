using Microsoft.EntityFrameworkCore;
using UnitFlow360.Core.Entities;
using UnitFlow360.Infrastructure.Data;

namespace UnitFlow360.Infrastructure.Services;

public sealed record DispatchableOrderRow(string OrderNumber, DateTime OrderDate, string PartyName, string Status, int LineCount, decimal OrderedQuantity, decimal DispatchedQuantity, decimal PendingQuantity);
public sealed record DispatchableLineRow(int SalesOrderLineId, int ItemId, string ItemCode, string ItemName, string Unit, decimal Ordered, decimal Dispatched, decimal Pending, decimal UnitPrice);
public sealed record DispatchChallanLine(string ItemCode, string ItemName, string Unit, decimal Quantity);
public sealed record DispatchChallanData(string DispatchNumber, DateTime DispatchDate, string PartyCode, string PartyName, string Transporter, string VehicleNumber, string LrNumber, string Notes, string OrderNumbers, IReadOnlyList<DispatchChallanLine> Lines)
{ public decimal TotalQuantity => Lines.Sum(x => x.Quantity); }
public sealed record DispatchStatusHistoryRow(string Status, DateTime UpdatedAtUtc, string ReceivedBy, string Notes);
public sealed record DispatchRegisterRow(string DispatchNumber, DateTime DispatchDate, string PartyCode, string PartyName, string Transporter, string VehicleNumber, string LrNumber, int LineCount, decimal TotalQuantity, string Status);
public sealed record DispatchLineRequest(int SalesOrderLineId, decimal Quantity);
public sealed record DispatchPartyOption(int Id, string Code, string Name, string? TransporterName);
public sealed class ConsolidatedDispatchLine
{
    public int SalesOrderLineId { get; init; }
    public string OrderNumber { get; init; } = "";
    public DateTime OrderDate { get; init; }
    public string ItemCode { get; init; } = "";
    public string ItemName { get; init; } = "";
    public string Unit { get; init; } = "";
    public decimal Ordered { get; init; }
    public decimal PreviouslyDispatched { get; init; }
    public decimal Pending { get; init; }
    public decimal PackedAvailable { get; init; }
    public decimal DispatchNow { get; set; }
}

public sealed class DispatchService
{
    private readonly Func<UnitFlow360DbContext> _contextFactory;
    public DispatchService() : this(DatabaseBootstrapper.CreateDbContext) { }
    public DispatchService(Func<UnitFlow360DbContext> contextFactory)
        => _contextFactory = contextFactory ?? throw new ArgumentNullException(nameof(contextFactory));
    private UnitFlow360DbContext CreateContext() => _contextFactory();

    // A consolidated dispatch may consume reservations belonging to the selected customer's
    // included orders, but it must leave stock reserved for every other open order untouched.
    public static bool CanDispatchAgainstOtherReservations(
        decimal onHand, decimal reservedForOtherOrders, decimal dispatchQuantity)
        => onHand >= 0 && reservedForOtherOrders >= 0 && dispatchQuantity > 0
            && dispatchQuantity <= Math.Max(0m, onHand - reservedForOtherOrders);

    public static List<DispatchLineRequest> ValidateDispatchRequests(IEnumerable<DispatchLineRequest> requestedLines)
    {
        ArgumentNullException.ThrowIfNull(requestedLines);
        var lines = requestedLines.ToList();
        if (lines.Count == 0) throw new InvalidOperationException("Enter at least one dispatch quantity.");
        if (lines.Any(x => x.Quantity <= 0 || decimal.Round(x.Quantity, 3) != x.Quantity))
            throw new InvalidOperationException("Dispatch quantities must be positive and have no more than 3 decimal places.");
        if (lines.GroupBy(x => x.SalesOrderLineId).Any(g => g.Count() > 1))
            throw new InvalidOperationException("A sales order line can appear only once in a dispatch.");
        return lines;
    }
    public IReadOnlyList<DispatchableOrderRow> GetDispatchableOrders(string? search = null)
    {
        using var db = CreateContext();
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
        using var db = CreateContext();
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
        if (string.IsNullOrWhiteSpace(orderNumber)) throw new InvalidOperationException("Select a sales order.");
        var lines = ValidateDispatchRequests(requestedLines);

        using var db = CreateContext();
        using var tx = db.Database.BeginTransaction();
        var order = db.SalesOrders.Include(x => x.Lines).SingleOrDefault(x => x.OrderNumber == orderNumber.Trim())
            ?? throw new InvalidOperationException("Sales order not found.");
        if (order.Status is not ("Confirmed" or "PartiallyDispatched"))
            throw new InvalidOperationException("Only confirmed orders can be dispatched.");
        if (dispatchDate.Date < order.OrderDate.Date)
            throw new InvalidOperationException("Dispatch date cannot be earlier than the customer order date.");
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

        var packLinesForDispatch = db.PackingLines.Include(x => x.PackingDocument)
            .Where(x => requestedIds.Contains(x.SalesOrderLineId))
            .OrderBy(x => x.PackingDocument!.PackingDate).ThenBy(x => x.Id).ToList();
        if (packLinesForDispatch.Any(x => x.PackingDocument!.PackingDate.Date > dispatchDate.Date))
            throw new InvalidOperationException("Dispatch date cannot be earlier than the packing date.");
        var packIds = packLinesForDispatch.Select(x => x.Id).ToList();
        var dispatchedByPack = db.DispatchLines.Where(x => x.PackingLineId.HasValue && packIds.Contains(x.PackingLineId.Value))
            .GroupBy(x => x.PackingLineId!.Value).Select(g => new { Id = g.Key, Quantity = g.Sum(y => y.Quantity) })
            .ToDictionary(x => x.Id, x => x.Quantity);
        foreach (var request in lines)
        {
            var packedAvailable = packLinesForDispatch.Where(x => x.SalesOrderLineId == request.SalesOrderLineId)
                .Sum(x => Math.Max(0m, x.Quantity - dispatchedByPack.GetValueOrDefault(x.Id)));
            if (request.Quantity > packedAvailable)
                throw new InvalidOperationException($"Dispatch quantity exceeds packed and undispatched quantity for {orderLines[request.SalesOrderLineId].ItemCodeSnapshot}. Packed available: {packedAvailable:0.###}.");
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
            var remaining = request.Quantity;
            foreach (var packLine in packLinesForDispatch.Where(x => x.SalesOrderLineId == source.Id))
            {
                var available = Math.Max(0m, packLine.Quantity - dispatchedByPack.GetValueOrDefault(packLine.Id));
                var take = Math.Min(remaining, available);
                if (take <= 0) continue;
                dispatch.Lines.Add(new DispatchLine
                {
                    SalesOrderLineId = source.Id, PackingLineId = packLine.Id, ItemId = source.ItemId,
                    ItemCodeSnapshot = source.ItemCodeSnapshot, ItemNameSnapshot = source.ItemNameSnapshot,
                    UnitOfMeasureSnapshot = source.UnitOfMeasureSnapshot, Quantity = take
                });
                remaining -= take;
                if (remaining == 0) break;
            }
            if (remaining > 0) throw new InvalidOperationException("Packed quantity changed while preparing the dispatch. Refresh and try again.");
        }
        db.DispatchDocuments.Add(dispatch);
        db.DispatchStatusUpdates.Add(new DispatchStatusUpdate
        {
            DispatchDocument = dispatch,
            Status = "Posted",
            UpdatedAtUtc = DateTime.UtcNow,
            Notes = "Dispatch posted."
        });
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
                x.Type is "Issue" or "AdjustmentOut" ? -x.Quantity :
                x.Type == "StocktakeDelta" ? x.Quantity : 0m);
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
        db.SaveChanges();
        tx.Commit();
        return number;
    }


    public IReadOnlyList<DispatchPartyOption> GetDispatchableParties()
    {
        using var db = CreateContext();
        return db.SalesOrders.AsNoTracking()
            .Where(x => x.Status == "Confirmed" || x.Status == "PartiallyDispatched")
            .Select(x => new { x.PartyId, x.PartyCodeSnapshot, x.PartyNameSnapshot })
            .Distinct().OrderBy(x => x.PartyNameSnapshot)
            .Select(x => new DispatchPartyOption(x.PartyId, x.PartyCodeSnapshot, x.PartyNameSnapshot,
                db.Parties.Where(p => p.Id == x.PartyId).Select(p => p.TransporterName).FirstOrDefault()))
            .ToList();
    }

    public IReadOnlyList<ConsolidatedDispatchLine> GetPendingLinesForParty(int partyId, string? orderSearch = null)
    {
        using var db = CreateContext();
        var query = db.SalesOrders.AsNoTracking().Include(x => x.Lines)
            .Where(x => x.PartyId == partyId && (x.Status == "Confirmed" || x.Status == "PartiallyDispatched"));
        if (!string.IsNullOrWhiteSpace(orderSearch))
        {
            var term = orderSearch.Trim().ToLowerInvariant();
            query = query.Where(x => x.OrderNumber.ToLower().Contains(term));
        }
        var orders = query.OrderBy(x => x.OrderDate).ThenBy(x => x.OrderNumber).ToList();
        var ids = orders.SelectMany(x => x.Lines).Select(x => x.Id).ToList();
        var shipped = db.DispatchLines.AsNoTracking().Where(x => ids.Contains(x.SalesOrderLineId))
            .GroupBy(x => x.SalesOrderLineId)
            .Select(g => new { Id = g.Key, Quantity = g.Sum(y => y.Quantity) })
            .ToDictionary(x => x.Id, x => x.Quantity);
        var packLines = db.PackingLines.AsNoTracking().Where(x => ids.Contains(x.SalesOrderLineId))
            .Select(x => new { x.Id, x.SalesOrderLineId, x.Quantity }).ToList();
        var packed = packLines.GroupBy(x => x.SalesOrderLineId)
            .ToDictionary(g => g.Key, g => g.Sum(x => x.Quantity));
        var packIds = packLines.Select(x => x.Id).ToList();
        var dispatchedPack = db.DispatchLines.AsNoTracking()
            .Where(x => x.PackingLineId.HasValue && packIds.Contains(x.PackingLineId.Value))
            .Select(x => new { PackingLineId = x.PackingLineId!.Value, x.Quantity }).ToList();
        var dispatchedFromPacks = packLines.GroupJoin(dispatchedPack, p => p.Id, d => d.PackingLineId,
                (p, ds) => new { p.SalesOrderLineId, Quantity = ds.Sum(x => x.Quantity) })
            .GroupBy(x => x.SalesOrderLineId).ToDictionary(g => g.Key, g => g.Sum(x => x.Quantity));
        return orders.SelectMany(order => order.Lines.Select(line =>
        {
            var done = shipped.GetValueOrDefault(line.Id);
            var packedAvailable = Math.Max(0m, packed.GetValueOrDefault(line.Id)
                - dispatchedFromPacks.GetValueOrDefault(line.Id));
            return new ConsolidatedDispatchLine
            {
                SalesOrderLineId = line.Id, OrderNumber = order.OrderNumber, OrderDate = order.OrderDate,
                ItemCode = line.ItemCodeSnapshot, ItemName = line.ItemNameSnapshot,
                Unit = line.UnitOfMeasureSnapshot, Ordered = line.Quantity,
                PreviouslyDispatched = done, Pending = line.Quantity - done, PackedAvailable = packedAvailable
            };
        })).Where(x => x.Pending > 0).ToList();
    }

    public string CreateConsolidatedDispatch(int partyId, DateTime dispatchDate,
        IEnumerable<DispatchLineRequest> requestedLines, string? transporter = null,
        string? vehicleNumber = null, string? lrNumber = null, string? notes = null)
    {
        var requests = ValidateDispatchRequests(requestedLines);

        using var db = CreateContext();
        using var tx = db.Database.BeginTransaction();
        var party = db.Parties.SingleOrDefault(x => x.Id == partyId)
            ?? throw new InvalidOperationException("Customer not found.");
        var ids = requests.Select(x => x.SalesOrderLineId).ToList();
        var sourceLines = db.SalesOrderLines.Include(x => x.SalesOrder)
            .ThenInclude(x => x!.Lines)
            .Where(x => ids.Contains(x.Id)).ToList();
        if (sourceLines.Count != ids.Count || sourceLines.Any(x => x.SalesOrder!.PartyId != partyId
            || x.SalesOrder.Status is not ("Confirmed" or "PartiallyDispatched")))
            throw new InvalidOperationException("All selected lines must belong to this customer and to open confirmed orders.");
        if (sourceLines.Any(x => dispatchDate.Date < x.SalesOrder!.OrderDate.Date))
            throw new InvalidOperationException("Dispatch date cannot be earlier than a selected customer order date.");

        var shipped = db.DispatchLines.Where(x => ids.Contains(x.SalesOrderLineId))
            .GroupBy(x => x.SalesOrderLineId).Select(g => new { Id = g.Key, Quantity = g.Sum(y => y.Quantity) })
            .ToDictionary(x => x.Id, x => x.Quantity);
        var sourceById = sourceLines.ToDictionary(x => x.Id);
        foreach (var request in requests)
        {
            var pending = sourceById[request.SalesOrderLineId].Quantity - shipped.GetValueOrDefault(request.SalesOrderLineId);
            if (request.Quantity > pending)
                throw new InvalidOperationException($"Dispatch quantity exceeds pending quantity for {sourceById[request.SalesOrderLineId].ItemCodeSnapshot}. Pending: {pending:0.###}.");
        }

        var packLinesForDispatch = db.PackingLines.Include(x => x.PackingDocument)
            .Where(x => ids.Contains(x.SalesOrderLineId))
            .OrderBy(x => x.PackingDocument!.PackingDate).ThenBy(x => x.Id).ToList();
        if (packLinesForDispatch.Any(x => x.PackingDocument!.PackingDate.Date > dispatchDate.Date))
            throw new InvalidOperationException("Dispatch date cannot be earlier than the packing date.");
        var packLineIds = packLinesForDispatch.Select(x => x.Id).ToList();
        var dispatchedByPackLine = db.DispatchLines.Where(x => x.PackingLineId.HasValue
                && packLineIds.Contains(x.PackingLineId.Value))
            .GroupBy(x => x.PackingLineId!.Value)
            .Select(g => new { Id = g.Key, Quantity = g.Sum(y => y.Quantity) })
            .ToDictionary(x => x.Id, x => x.Quantity);
        foreach (var request in requests)
        {
            var packedAvailable = packLinesForDispatch.Where(x => x.SalesOrderLineId == request.SalesOrderLineId)
                .Sum(x => Math.Max(0m, x.Quantity - dispatchedByPackLine.GetValueOrDefault(x.Id)));
            if (request.Quantity > packedAvailable)
                throw new InvalidOperationException($"Dispatch quantity exceeds packed and undispatched quantity for {sourceById[request.SalesOrderLineId].ItemCodeSnapshot}. Packed available: {packedAvailable:0.###}.");
        }

        var quantitiesByItem = requests.GroupBy(x => sourceById[x.SalesOrderLineId].ItemId)
            .ToDictionary(g => g.Key, g => g.Sum(x => x.Quantity));
        var includedOrderIds = sourceLines.Select(x => x.SalesOrderId).Distinct().ToList();
        foreach (var (itemId, dispatchQty) in quantitiesByItem)
        {
            var movements = db.StockMovementLines.AsNoTracking().Where(x => x.ItemId == itemId)
                .Select(x => new { x.Quantity, Type = x.StockMovement!.MovementType }).ToList();
            var onHand = movements.Sum(x => x.Type is "Opening" or "Receipt" or "Adjustment" ? x.Quantity
                : x.Type is "Issue" or "AdjustmentOut" ? -x.Quantity
                : x.Type == "StocktakeDelta" ? x.Quantity : 0m);

            // Exclude all orders represented in this dispatch: their reservations are the
            // only commitments this dispatch is allowed to consume.
            var otherOpenLines = db.SalesOrderLines.AsNoTracking()
                .Where(x => x.ItemId == itemId && !includedOrderIds.Contains(x.SalesOrderId)
                    && (x.SalesOrder!.Status == "Confirmed" || x.SalesOrder.Status == "PartiallyDispatched"))
                .Select(x => new { x.Id, x.Quantity }).ToList();
            var otherIds = otherOpenLines.Select(x => x.Id).ToList();
            var otherDispatched = db.DispatchLines.AsNoTracking().Where(x => otherIds.Contains(x.SalesOrderLineId))
                .GroupBy(x => x.SalesOrderLineId).Select(g => new { Id = g.Key, Quantity = g.Sum(y => y.Quantity) })
                .ToDictionary(x => x.Id, x => x.Quantity);
            var reservedForOthers = otherOpenLines.Sum(x =>
                Math.Max(0m, x.Quantity - otherDispatched.GetValueOrDefault(x.Id)));

            if (!CanDispatchAgainstOtherReservations(onHand, reservedForOthers, dispatchQty))
                throw new InvalidOperationException(
                    $"Dispatch would consume stock reserved for another customer for item ID {itemId}. " +
                    $"Available after other orders' reservations: {Math.Max(0m, onHand - reservedForOthers):0.###}; requested: {dispatchQty:0.###}.");
        }

        var prefix = $"DSP-{dispatchDate:yyyy}-";
        var last = db.DispatchDocuments.Where(x => x.DispatchNumber.StartsWith(prefix))
            .Select(x => x.DispatchNumber).OrderByDescending(x => x).FirstOrDefault();
        var sequence = 1;
        if (last is not null && int.TryParse(last[prefix.Length..], out var previous)) sequence = previous + 1;
        var number = prefix + sequence.ToString("D6");
        var dispatch = new DispatchDocument
        {
            DispatchNumber = number, DispatchDate = dispatchDate.Date, PartyId = party.Id,
            PartyCodeSnapshot = party.Code, PartyNameSnapshot = party.Name,
            TransporterName = Clean(transporter), VehicleNumber = Clean(vehicleNumber),
            LrNumber = Clean(lrNumber), Notes = Clean(notes), Status = "Posted"
        };
        foreach (var request in requests)
        {
            var source = sourceById[request.SalesOrderLineId];
            var remaining = request.Quantity;
            foreach (var packLine in packLinesForDispatch.Where(x => x.SalesOrderLineId == source.Id))
            {
                var available = Math.Max(0m, packLine.Quantity - dispatchedByPackLine.GetValueOrDefault(packLine.Id));
                var take = Math.Min(remaining, available);
                if (take <= 0) continue;
                dispatch.Lines.Add(new DispatchLine
                {
                    SalesOrderLineId = source.Id, PackingLineId = packLine.Id, ItemId = source.ItemId,
                    ItemCodeSnapshot = source.ItemCodeSnapshot, ItemNameSnapshot = source.ItemNameSnapshot,
                    UnitOfMeasureSnapshot = source.UnitOfMeasureSnapshot, Quantity = take
                });
                remaining -= take;
                if (remaining == 0) break;
            }
            if (remaining > 0) throw new InvalidOperationException("Packed quantity changed while preparing the dispatch. Refresh and try again.");
        }
        db.DispatchDocuments.Add(dispatch);
        db.DispatchStatusUpdates.Add(new DispatchStatusUpdate
        {
            DispatchDocument = dispatch,
            Status = "Posted",
            UpdatedAtUtc = DateTime.UtcNow,
            Notes = "Dispatch posted."
        });
        db.StockMovements.Add(new StockMovement
        {
            DocumentNumber = number, MovementType = "Issue", MovementDate = dispatchDate.Date,
            Reference = string.Join(", ", sourceLines.Select(x => x.SalesOrder!.OrderNumber).Distinct()),
            Notes = "Customer dispatch " + number,
            Lines = dispatch.Lines.Select(x => new StockMovementLine
            {
                ItemId = x.ItemId, ItemCodeSnapshot = x.ItemCodeSnapshot,
                ItemNameSnapshot = x.ItemNameSnapshot, UnitOfMeasureSnapshot = x.UnitOfMeasureSnapshot,
                Quantity = x.Quantity
            }).ToList()
        });
        db.SaveChanges();

        foreach (var order in sourceLines.Select(x => x.SalesOrder!).DistinctBy(x => x.Id))
        {
            var orderLineIds = order.Lines.Select(x => x.Id).ToList();
            var dispatchedTotal = db.DispatchLines.Where(x => orderLineIds.Contains(x.SalesOrderLineId))
                .ToList().Sum(x => x.Quantity);
            var orderedTotal = order.Lines.Sum(x => x.Quantity);
            order.Status = dispatchedTotal >= orderedTotal ? "Dispatched" : "PartiallyDispatched";
            order.UpdatedAtUtc = DateTime.UtcNow;
        }
        db.SaveChanges();
        tx.Commit();
        return number;
    }

    public DispatchChallanData GetChallan(string dispatchNumber)
    {
        if (string.IsNullOrWhiteSpace(dispatchNumber))
            throw new InvalidOperationException("Select a dispatch document.");

        using var db = CreateContext();
        var document = db.DispatchDocuments.AsNoTracking()
            .Include(x => x.Lines)
            .SingleOrDefault(x => x.DispatchNumber == dispatchNumber.Trim())
            ?? throw new InvalidOperationException("Dispatch document not found.");

        var orderLineIds = document.Lines.Select(x => x.SalesOrderLineId).Distinct().ToList();
        var orderNumbers = db.SalesOrderLines.AsNoTracking()
            .Where(x => orderLineIds.Contains(x.Id))
            .Select(x => x.SalesOrder!.OrderNumber)
            .Distinct().OrderBy(x => x).ToList();

        return new DispatchChallanData(
            document.DispatchNumber, document.DispatchDate, document.PartyCodeSnapshot,
            document.PartyNameSnapshot, document.TransporterName ?? string.Empty,
            document.VehicleNumber ?? string.Empty, document.LrNumber ?? string.Empty,
            document.Notes ?? string.Empty, string.Join(", ", orderNumbers),
            document.Lines.OrderBy(x => x.ItemCodeSnapshot).ThenBy(x => x.ItemNameSnapshot)
                .Select(x => new DispatchChallanLine(x.ItemCodeSnapshot, x.ItemNameSnapshot,
                    x.UnitOfMeasureSnapshot, x.Quantity)).ToList());
    }

    public static bool IsValidDeliveryStatusTransition(string currentStatus, string nextStatus)
    {
        var current = (currentStatus ?? string.Empty).Trim();
        var next = (nextStatus ?? string.Empty).Trim();
        return (current, next) switch
        {
            ("Posted", "In Transit") => true,
            ("In Transit", "Delivered") => true,
            ("In Transit", "Delivery Failed") => true,
            ("Delivery Failed", "In Transit") => true,
            ("Delivery Failed", "Delivered") => true,
            _ => false
        };
    }

    public void UpdateDeliveryStatus(string dispatchNumber, string nextStatus, string? receivedBy, string? notes)
    {
        if (string.IsNullOrWhiteSpace(dispatchNumber))
            throw new InvalidOperationException("Select a dispatch document.");
        var status = (nextStatus ?? string.Empty).Trim();
        if (status is not ("In Transit" or "Delivered" or "Delivery Failed"))
            throw new InvalidOperationException("Choose In Transit, Delivered or Delivery Failed.");
        var receiver = Clean(receivedBy);
        var note = Clean(notes);
        if (receiver?.Length > 150 || note?.Length > 500)
            throw new InvalidOperationException("Receiver name is limited to 150 characters and notes to 500 characters.");
        if (status == "Delivered" && receiver is null)
            throw new InvalidOperationException("Enter the name of the person who received the goods.");

        using var db = CreateContext();
        using var transaction = db.Database.BeginTransaction();
        var document = db.DispatchDocuments.SingleOrDefault(x => x.DispatchNumber == dispatchNumber.Trim())
            ?? throw new InvalidOperationException("Dispatch document not found.");
        if (!IsValidDeliveryStatusTransition(document.Status, status))
            throw new InvalidOperationException($"Delivery status cannot change from '{document.Status}' to '{status}'.");
        document.Status = status;
        db.DispatchStatusUpdates.Add(new DispatchStatusUpdate
        {
            DispatchDocumentId = document.Id,
            Status = status,
            UpdatedAtUtc = DateTime.UtcNow,
            ReceivedBy = receiver,
            Notes = note
        });
        db.SaveChanges();
        transaction.Commit();
    }

    public IReadOnlyList<DispatchStatusHistoryRow> GetDeliveryHistory(string dispatchNumber)
    {
        using var db = CreateContext();
        return db.DispatchStatusUpdates.AsNoTracking()
            .Where(x => x.DispatchDocument!.DispatchNumber == dispatchNumber)
            .OrderByDescending(x => x.UpdatedAtUtc).ThenByDescending(x => x.Id)
            .Select(x => new DispatchStatusHistoryRow(x.Status, x.UpdatedAtUtc,
                x.ReceivedBy ?? string.Empty, x.Notes ?? string.Empty)).ToList();
    }

    public IReadOnlyList<DispatchRegisterRow> GetRegister(string? search = null)
    {
        using var db = CreateContext();
        var q = db.DispatchDocuments.AsNoTracking().Include(x => x.Lines).AsQueryable();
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

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}