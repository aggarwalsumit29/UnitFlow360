using Microsoft.EntityFrameworkCore;
using UnitFlow360.Core.Entities;
using UnitFlow360.Infrastructure.Data;

namespace UnitFlow360.Infrastructure.Services;

public sealed record PackableOrderRow(string OrderNumber, DateTime OrderDate, string PartyName,
    string Status, int LineCount, decimal OrderedQuantity, decimal PackedAvailable,
    decimal DispatchedQuantity, decimal RemainingToPack);
public sealed record PackableLineRow(int SalesOrderLineId, int ItemId, string ItemCode,
    string ItemName, string Unit, decimal Ordered, decimal Dispatched, decimal PackedAvailable,
    decimal RemainingToPack);
public sealed record PackingLineRequest(int SalesOrderLineId, decimal Quantity);
public sealed record PackingSlipLine(string ItemCode, string ItemName, string Unit, decimal Quantity);
public sealed record PackingSlipData(string PackingNumber, DateTime PackingDate, string OrderNumber, string PartyCode, string PartyName, string Notes, IReadOnlyList<PackingSlipLine> Lines)
{ public decimal TotalQuantity => Lines.Sum(x => x.Quantity); }
public sealed record PackingRegisterRow(string PackingNumber, DateTime PackingDate,
    string OrderNumber, string PartyName, int LineCount, decimal TotalQuantity, string Status);

public sealed class PackingService
{
    private readonly Func<UnitFlow360DbContext> _contextFactory;
    public PackingService() : this(DatabaseBootstrapper.CreateDbContext) { }
    public PackingService(Func<UnitFlow360DbContext> contextFactory)
        => _contextFactory = contextFactory ?? throw new ArgumentNullException(nameof(contextFactory));
    private UnitFlow360DbContext CreateContext() => _contextFactory();

    public static List<PackingLineRequest> ValidateRequests(IEnumerable<PackingLineRequest> requests)
    {
        ArgumentNullException.ThrowIfNull(requests);
        var lines = requests.ToList();
        if (lines.Count == 0) throw new InvalidOperationException("Enter at least one packing quantity.");
        if (lines.Any(x => x.Quantity <= 0 || decimal.Round(x.Quantity, 3) != x.Quantity))
            throw new InvalidOperationException("Packing quantities must be positive and have no more than 3 decimal places.");
        if (lines.GroupBy(x => x.SalesOrderLineId).Any(g => g.Count() > 1))
            throw new InvalidOperationException("An order line can appear only once in a packing document.");
        return lines;
    }

    public static IReadOnlyList<PackableLineRow> BuildPackableLines(
        IEnumerable<SalesOrderLine> orderLines,
        IReadOnlyDictionary<int, decimal> dispatched,
        IReadOnlyDictionary<int, decimal> packed,
        IReadOnlyDictionary<int, decimal> dispatchedFromPacks)
    {
        ArgumentNullException.ThrowIfNull(orderLines);
        ArgumentNullException.ThrowIfNull(dispatched);
        ArgumentNullException.ThrowIfNull(packed);
        ArgumentNullException.ThrowIfNull(dispatchedFromPacks);
        return orderLines.Select(line =>
        {
            var shipped = dispatched.GetValueOrDefault(line.Id);
            var packedAvailable = Math.Max(0m, packed.GetValueOrDefault(line.Id)
                - dispatchedFromPacks.GetValueOrDefault(line.Id));
            var remaining = Math.Max(0m, line.Quantity - shipped - packedAvailable);
            return new PackableLineRow(line.Id, line.ItemId, line.ItemCodeSnapshot,
                line.ItemNameSnapshot, line.UnitOfMeasureSnapshot, line.Quantity,
                shipped, packedAvailable, remaining);
        }).Where(x => x.RemainingToPack > 0)
          .OrderBy(x => x.ItemCode).ThenBy(x => x.SalesOrderLineId).ToList();
    }

    public IReadOnlyList<PackableOrderRow> GetPackableOrders(string? search = null)
    {
        using var db = CreateContext();
        var query = db.SalesOrders.AsNoTracking().Include(x => x.Lines)
            .Where(x => x.Status == "Confirmed" || x.Status == "PartiallyDispatched");
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLowerInvariant();
            query = query.Where(x => x.OrderNumber.ToLower().Contains(term)
                || x.PartyNameSnapshot.ToLower().Contains(term));
        }
        var orders = query.OrderBy(x => x.OrderDate).ThenBy(x => x.OrderNumber).ToList();
        var lineIds = orders.SelectMany(x => x.Lines).Select(x => x.Id).ToList();
        var dispatched = db.DispatchLines.AsNoTracking().Where(x => lineIds.Contains(x.SalesOrderLineId))
            .GroupBy(x => x.SalesOrderLineId).Select(g => new { Id = g.Key, Qty = g.Sum(y => y.Quantity) })
            .ToDictionary(x => x.Id, x => x.Qty);
        var packingLines = db.PackingLines.AsNoTracking().Where(x => lineIds.Contains(x.SalesOrderLineId))
            .Select(x => new { x.Id, x.SalesOrderLineId, x.Quantity }).ToList();
        var packed = packingLines.GroupBy(x => x.SalesOrderLineId)
            .ToDictionary(g => g.Key, g => g.Sum(x => x.Quantity));
        var packIds = packingLines.Select(x => x.Id).ToList();
        var dispatchedPackIds = db.DispatchLines.AsNoTracking().Where(x => x.PackingLineId.HasValue && packIds.Contains(x.PackingLineId.Value))
            .Select(x => new { PackingLineId = x.PackingLineId!.Value, x.Quantity }).ToList();
        var dispatchedFromPacks = packingLines.GroupJoin(dispatchedPackIds,
                p => p.Id, d => d.PackingLineId, (p, ds) => new { p.SalesOrderLineId, Quantity = ds.Sum(x => x.Quantity) })
            .GroupBy(x => x.SalesOrderLineId).ToDictionary(g => g.Key, g => g.Sum(x => x.Quantity));
        return orders.Select(order =>
        {
            var rows = BuildPackableLines(order.Lines, dispatched, packed, dispatchedFromPacks);
            var ordered = order.Lines.Sum(x => x.Quantity);
            var shipped = order.Lines.Sum(x => dispatched.GetValueOrDefault(x.Id));
            var packedAvailable = order.Lines.Sum(x => Math.Max(0m,
                packed.GetValueOrDefault(x.Id) - dispatchedFromPacks.GetValueOrDefault(x.Id)));
            return new PackableOrderRow(order.OrderNumber, order.OrderDate, order.PartyNameSnapshot,
                order.Status, rows.Count, ordered, packedAvailable, shipped,
                rows.Sum(x => x.RemainingToPack));
        }).Where(x => x.RemainingToPack > 0).ToList();
    }

    public IReadOnlyList<PackableLineRow> GetPackableLines(string orderNumber)
    {
        if (string.IsNullOrWhiteSpace(orderNumber)) return Array.Empty<PackableLineRow>();
        using var db = CreateContext();
        var order = db.SalesOrders.AsNoTracking().Include(x => x.Lines)
            .SingleOrDefault(x => x.OrderNumber == orderNumber.Trim())
            ?? throw new InvalidOperationException("Sales order not found.");
        if (order.Status is not ("Confirmed" or "PartiallyDispatched"))
            throw new InvalidOperationException("Only confirmed or partially dispatched orders can be packed.");
        var ids = order.Lines.Select(x => x.Id).ToList();
        var dispatched = db.DispatchLines.AsNoTracking().Where(x => ids.Contains(x.SalesOrderLineId))
            .GroupBy(x => x.SalesOrderLineId).Select(g => new { Id = g.Key, Qty = g.Sum(y => y.Quantity) })
            .ToDictionary(x => x.Id, x => x.Qty);
        var packingLines = db.PackingLines.AsNoTracking().Where(x => ids.Contains(x.SalesOrderLineId))
            .Select(x => new { x.Id, x.SalesOrderLineId, x.Quantity }).ToList();
        var packed = packingLines.GroupBy(x => x.SalesOrderLineId)
            .ToDictionary(g => g.Key, g => g.Sum(x => x.Quantity));
        var packIds = packingLines.Select(x => x.Id).ToList();
        var dispatchedPackIds = db.DispatchLines.AsNoTracking().Where(x => x.PackingLineId.HasValue && packIds.Contains(x.PackingLineId.Value))
            .Select(x => new { PackingLineId = x.PackingLineId!.Value, x.Quantity }).ToList();
        var dispatchedFromPacks = packingLines.GroupJoin(dispatchedPackIds,
                p => p.Id, d => d.PackingLineId, (p, ds) => new { p.SalesOrderLineId, Quantity = ds.Sum(x => x.Quantity) })
            .GroupBy(x => x.SalesOrderLineId).ToDictionary(g => g.Key, g => g.Sum(x => x.Quantity));
        return BuildPackableLines(order.Lines, dispatched, packed, dispatchedFromPacks);
    }

    public string CreatePacking(string orderNumber, DateTime packingDate,
        IEnumerable<PackingLineRequest> requestedLines, string? notes = null)
    {
        if (string.IsNullOrWhiteSpace(orderNumber)) throw new InvalidOperationException("Select a sales order.");
        var requests = ValidateRequests(requestedLines);
        using var db = CreateContext();
        using var transaction = db.Database.BeginTransaction();
        var order = db.SalesOrders.Include(x => x.Lines)
            .SingleOrDefault(x => x.OrderNumber == orderNumber.Trim())
            ?? throw new InvalidOperationException("Sales order not found.");
        if (order.Status is not ("Confirmed" or "PartiallyDispatched"))
            throw new InvalidOperationException("Only confirmed or partially dispatched orders can be packed.");
        if (packingDate.Date < order.OrderDate.Date)
            throw new InvalidOperationException("Packing date cannot be earlier than the customer order date.");
        var source = order.Lines.ToDictionary(x => x.Id);
        var ids = requests.Select(x => x.SalesOrderLineId).ToList();
        if (ids.Any(id => !source.ContainsKey(id)))
            throw new InvalidOperationException("A selected line does not belong to this sales order.");

        var dispatched = db.DispatchLines.Where(x => ids.Contains(x.SalesOrderLineId))
            .GroupBy(x => x.SalesOrderLineId).Select(g => new { Id = g.Key, Qty = g.Sum(y => y.Quantity) })
            .ToDictionary(x => x.Id, x => x.Qty);
        var packingLines = db.PackingLines.Where(x => ids.Contains(x.SalesOrderLineId))
            .Select(x => new { x.Id, x.SalesOrderLineId, x.Quantity }).ToList();
        var packed = packingLines.GroupBy(x => x.SalesOrderLineId)
            .ToDictionary(g => g.Key, g => g.Sum(x => x.Quantity));
        var packIds = packingLines.Select(x => x.Id).ToList();
        var dispatchedPackIds = db.DispatchLines.Where(x => x.PackingLineId.HasValue && packIds.Contains(x.PackingLineId.Value))
            .Select(x => new { PackingLineId = x.PackingLineId!.Value, x.Quantity }).ToList();
        var dispatchedFromPacks = packingLines.GroupJoin(dispatchedPackIds,
                p => p.Id, d => d.PackingLineId, (p, ds) => new { p.SalesOrderLineId, Quantity = ds.Sum(x => x.Quantity) })
            .GroupBy(x => x.SalesOrderLineId).ToDictionary(g => g.Key, g => g.Sum(x => x.Quantity));

        foreach (var request in requests)
        {
            var line = source[request.SalesOrderLineId];
            var packedAvailable = Math.Max(0m, packed.GetValueOrDefault(line.Id)
                - dispatchedFromPacks.GetValueOrDefault(line.Id));
            var remaining = Math.Max(0m, line.Quantity - dispatched.GetValueOrDefault(line.Id) - packedAvailable);
            if (request.Quantity > remaining)
                throw new InvalidOperationException($"Packing quantity exceeds remaining unpacked quantity for {line.ItemCodeSnapshot}. Remaining to pack: {remaining:0.###}.");
        }

        var prefix = $"PK-{packingDate:yyyy}-";
        var last = db.PackingDocuments.Where(x => x.PackingNumber.StartsWith(prefix))
            .Select(x => x.PackingNumber).OrderByDescending(x => x).FirstOrDefault();
        var sequence = 1;
        if (last is not null && int.TryParse(last[prefix.Length..], out var parsed)) sequence = parsed + 1;
        var document = new PackingDocument
        {
            PackingNumber = prefix + sequence.ToString("D6"),
            PackingDate = packingDate.Date,
            SalesOrderId = order.Id,
            PartyId = order.PartyId,
            PartyCodeSnapshot = order.PartyCodeSnapshot,
            PartyNameSnapshot = order.PartyNameSnapshot,
            Status = "Posted",
            Notes = Clean(notes)
        };
        foreach (var request in requests)
        {
            var line = source[request.SalesOrderLineId];
            document.Lines.Add(new PackingLine
            {
                SalesOrderLineId = line.Id,
                ItemId = line.ItemId,
                ItemCodeSnapshot = line.ItemCodeSnapshot,
                ItemNameSnapshot = line.ItemNameSnapshot,
                UnitOfMeasureSnapshot = line.UnitOfMeasureSnapshot,
                Quantity = request.Quantity
            });
        }
        db.PackingDocuments.Add(document);
        db.SaveChanges();
        transaction.Commit();
        return document.PackingNumber;
    }

    public PackingSlipData GetPackingSlip(string packingNumber)
    {
        if (string.IsNullOrWhiteSpace(packingNumber))
            throw new InvalidOperationException("Select a packing document.");

        using var db = CreateContext();
        var document = db.PackingDocuments.AsNoTracking()
            .Include(x => x.Lines)
            .Include(x => x.SalesOrder)
            .SingleOrDefault(x => x.PackingNumber == packingNumber.Trim())
            ?? throw new InvalidOperationException("Packing document not found.");

        return new PackingSlipData(
            document.PackingNumber, document.PackingDate, document.SalesOrder!.OrderNumber,
            document.PartyCodeSnapshot, document.PartyNameSnapshot, document.Notes ?? string.Empty,
            document.Lines.OrderBy(x => x.ItemCodeSnapshot).ThenBy(x => x.ItemNameSnapshot)
                .Select(x => new PackingSlipLine(x.ItemCodeSnapshot, x.ItemNameSnapshot,
                    x.UnitOfMeasureSnapshot, x.Quantity)).ToList());
    }

    public IReadOnlyList<PackingRegisterRow> GetRegister(string? search = null)
    {
        using var db = CreateContext();
        var query = db.PackingDocuments.AsNoTracking().Include(x => x.Lines).AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLowerInvariant();
            query = query.Where(x => x.PackingNumber.ToLower().Contains(term)
                || x.PartyNameSnapshot.ToLower().Contains(term)
                || x.SalesOrder!.OrderNumber.ToLower().Contains(term));
        }
        return query.OrderByDescending(x => x.PackingDate).ThenByDescending(x => x.Id)
            .Select(x => new PackingRegisterRow(x.PackingNumber, x.PackingDate,
                x.SalesOrder!.OrderNumber, x.PartyNameSnapshot, x.Lines.Count,
                x.Lines.Sum(l => l.Quantity), x.Status)).ToList();
    }

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
