using Microsoft.EntityFrameworkCore;
using UnitFlow360.Core.Entities;
using UnitFlow360.Infrastructure.Data;

namespace UnitFlow360.Infrastructure.Services;

public sealed record SupplierReturnableLine(int GoodsReceiptId, int GoodsReceiptLineId, string ReceiptNumber,
    string PurchaseOrderNumber, int ItemId, string ItemCode, string ItemName, string Unit,
    decimal AcceptedQuantity, decimal PreviouslyReturned, decimal PendingReturn);
public sealed record SupplierReturnLineInput(int GoodsReceiptLineId, decimal Quantity, string? Reason = null);
public sealed record SupplierReturnDetailLine(int Id, string ItemCode, string ItemName, string Unit, decimal ReturnedQuantity, decimal ReplacementReceivedQuantity, decimal ReplacementPendingQuantity);\npublic sealed record SupplierReturnRegisterRow(string ReturnNumber, DateTime ReturnDate,
    string SupplierName, string GoodsReceiptNumber, string ReturnType, string Status,
    int LineCount, decimal ReturnedQuantity, decimal ReplacementPendingQuantity);

public sealed class SupplierReturnService
{
    private readonly Func<UnitFlow360DbContext> _factory;
    public SupplierReturnService() : this(DatabaseBootstrapper.CreateDbContext) { }
    public SupplierReturnService(Func<UnitFlow360DbContext> factory)
        => _factory = factory ?? throw new ArgumentNullException(nameof(factory));

    public static decimal CalculatePendingReturn(decimal acceptedQuantity, decimal previouslyReturned)
    {
        if (acceptedQuantity < 0 || previouslyReturned < 0 || previouslyReturned > acceptedQuantity)
            throw new ArgumentOutOfRangeException(nameof(previouslyReturned), "Returned quantity must be between zero and accepted quantity.");
        return acceptedQuantity - previouslyReturned;
    }

    public static decimal CalculatePendingReplacement(decimal returnedQuantity, decimal replacementReceived)
    {
        if (returnedQuantity < 0 || replacementReceived < 0 || replacementReceived > returnedQuantity)
            throw new ArgumentOutOfRangeException(nameof(replacementReceived), "Replacement received must be between zero and returned quantity.");
        return returnedQuantity - replacementReceived;
    }

    public IReadOnlyList<SupplierReturnableLine> GetReturnableLines(string? search = null)
    {
        using var db = _factory();
        var query = db.GoodsReceiptLines.AsNoTracking()
            .Include(x => x.GoodsReceipt)
            .Where(x => x.GoodsReceipt!.Status == "Posted" && x.AcceptedQuantity > 0);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(x => x.GoodsReceipt!.ReceiptNumber.Contains(term)
                || x.ItemCodeSnapshot.Contains(term) || x.ItemNameSnapshot.Contains(term)
                || x.GoodsReceipt.SupplierNameSnapshot.Contains(term));
        }
        var lines = query.ToList();
        var ids = lines.Select(x => x.Id).ToList();
        var returned = db.SupplierReturnLines.AsNoTracking().Where(x => ids.Contains(x.GoodsReceiptLineId))
            .GroupBy(x => x.GoodsReceiptLineId)
            .Select(g => new { Id = g.Key, Quantity = g.Sum(y => y.Quantity) })
            .ToDictionary(x => x.Id, x => x.Quantity);
        return lines.Select(x => new SupplierReturnableLine(x.GoodsReceiptId, x.Id, x.GoodsReceipt!.ReceiptNumber,
            x.GoodsReceipt.PurchaseOrderNumberSnapshot, x.ItemId, x.ItemCodeSnapshot,
            x.ItemNameSnapshot, x.UnitOfMeasureSnapshot, x.AcceptedQuantity,
            returned.GetValueOrDefault(x.Id), CalculatePendingReturn(x.AcceptedQuantity, returned.GetValueOrDefault(x.Id))))
            .Where(x => x.PendingReturn > 0)
            .OrderByDescending(x => x.ReceiptNumber).ThenBy(x => x.ItemCode).ToList();
    }

    public string IssueReturn(int goodsReceiptId, DateTime returnDate, string returnType,
        IEnumerable<SupplierReturnLineInput> lines, string? reference = null, string? notes = null)
    {
        ArgumentNullException.ThrowIfNull(lines);
        var requested = lines.ToList();
        if (returnType is not ("Replacement" or "Credit"))
            throw new InvalidOperationException("Return type must be Replacement or Credit.");
        if (requested.Count == 0) throw new InvalidOperationException("Add at least one item to return.");
        if (requested.Any(x => x.GoodsReceiptLineId <= 0 || x.Quantity <= 0
            || decimal.Round(x.Quantity, 3) != x.Quantity))
            throw new InvalidOperationException("Return quantities must be positive with at most 3 decimal places.");
        if (requested.GroupBy(x => x.GoodsReceiptLineId).Any(g => g.Count() > 1))
            throw new InvalidOperationException("A received item can appear only once in a supplier return.");

        using var db = _factory();
        using var tx = db.Database.BeginTransaction();
        var receipt = db.GoodsReceipts.Include(x => x.Lines)
            .SingleOrDefault(x => x.Id == goodsReceiptId && x.Status == "Posted")
            ?? throw new InvalidOperationException("Select a posted goods receipt.");
        var ids = requested.Select(x => x.GoodsReceiptLineId).ToList();
        var sourceLines = receipt.Lines.Where(x => ids.Contains(x.Id)).ToList();
        if (sourceLines.Count != ids.Count)
            throw new InvalidOperationException("Every returned line must belong to the selected goods receipt.");
        var previous = db.SupplierReturnLines.Where(x => ids.Contains(x.GoodsReceiptLineId))
            .GroupBy(x => x.GoodsReceiptLineId)
            .Select(g => new { Id = g.Key, Quantity = g.Sum(y => y.Quantity) })
            .ToDictionary(x => x.Id, x => x.Quantity);
        var source = sourceLines.ToDictionary(x => x.Id);
        foreach (var line in requested)
        {
            var pending = source[line.GoodsReceiptLineId].AcceptedQuantity - previous.GetValueOrDefault(line.GoodsReceiptLineId);
            if (line.Quantity > pending)
                throw new InvalidOperationException($"Return quantity exceeds accepted quantity for {source[line.GoodsReceiptLineId].ItemCodeSnapshot}. Returnable: {pending:0.###}.");
        }

        var itemIds = sourceLines.Select(x => x.ItemId).Distinct().ToList();
        var stockLines = db.StockMovementLines.AsNoTracking().Where(x => itemIds.Contains(x.ItemId))
            .Select(x => new { x.ItemId, x.Quantity, Type = x.StockMovement!.MovementType }).ToList();
        var onHand = itemIds.ToDictionary(id => id, id => stockLines.Where(x => x.ItemId == id).Sum(x =>
            x.Type is "Opening" or "Receipt" or "Adjustment" ? x.Quantity
            : x.Type is "Issue" or "AdjustmentOut" ? -x.Quantity
            : x.Type == "StocktakeDelta" ? x.Quantity : 0m));
        foreach (var group in requested.GroupBy(x => source[x.GoodsReceiptLineId].ItemId))
        {
            var total = group.Sum(x => x.Quantity);
            if (total > onHand.GetValueOrDefault(group.Key))
                throw new InvalidOperationException($"Insufficient on-hand stock to return this quantity. Available: {onHand.GetValueOrDefault(group.Key):0.###}.");
        }

        var prefix = $"SR-{returnDate:yyyy}-";
        var last = db.SupplierReturns.Where(x => x.ReturnNumber.StartsWith(prefix))
            .Select(x => x.ReturnNumber).OrderByDescending(x => x).FirstOrDefault();
        var next = 1;
        if (last is not null && int.TryParse(last[prefix.Length..], out var parsed)) next = parsed + 1;
        var number = prefix + next.ToString("D6");
        var doc = new SupplierReturn
        {
            ReturnNumber = number, ReturnDate = returnDate.Date,
            SupplierId = receipt.SupplierId, SupplierNameSnapshot = receipt.SupplierNameSnapshot,
            GoodsReceiptId = receipt.Id, GoodsReceiptNumberSnapshot = receipt.ReceiptNumber,
            ReturnType = returnType, Status = returnType == "Replacement" ? "Replacement Pending" : "Credit Pending",
            Reference = Clean(reference), Notes = Clean(notes)
        };
        var movement = new StockMovement
        {
            DocumentNumber = NextStockDocumentNumber(db, returnDate), MovementType = "Issue",
            MovementDate = returnDate.Date, Reference = number,
            Notes = $"Supplier return {number} against {receipt.ReceiptNumber}"
        };
        foreach (var input in requested)
        {
            var sourceLine = source[input.GoodsReceiptLineId];
            doc.Lines.Add(new SupplierReturnLine
            {
                GoodsReceiptLineId = sourceLine.Id, ItemId = sourceLine.ItemId,
                ItemCodeSnapshot = sourceLine.ItemCodeSnapshot, ItemNameSnapshot = sourceLine.ItemNameSnapshot,
                UnitOfMeasureSnapshot = sourceLine.UnitOfMeasureSnapshot,
                Quantity = input.Quantity, Reason = Clean(input.Reason)
            });
            movement.Lines.Add(new StockMovementLine
            {
                ItemId = sourceLine.ItemId, ItemCodeSnapshot = sourceLine.ItemCodeSnapshot,
                ItemNameSnapshot = sourceLine.ItemNameSnapshot, UnitOfMeasureSnapshot = sourceLine.UnitOfMeasureSnapshot,
                Quantity = input.Quantity
            });
        }
        db.SupplierReturns.Add(doc);
        db.StockMovements.Add(movement);
        db.SaveChanges();
        tx.Commit();
        return number;
    }

    public void ReceiveReplacement(string returnNumber, int returnLineId, decimal quantity, DateTime receiptDate, string? notes = null)
    {
        if (quantity <= 0 || decimal.Round(quantity, 3) != quantity)
            throw new InvalidOperationException("Replacement quantity must be positive with at most 3 decimal places.");
        using var db = _factory();
        using var tx = db.Database.BeginTransaction();
        var doc = db.SupplierReturns.Include(x => x.Lines)
            .SingleOrDefault(x => x.ReturnNumber == returnNumber)
            ?? throw new InvalidOperationException("Supplier return was not found.");
        if (doc.ReturnType != "Replacement" || doc.Status is "Closed")
            throw new InvalidOperationException("This return is not awaiting a replacement.");
        var line = doc.Lines.SingleOrDefault(x => x.Id == returnLineId)
            ?? throw new InvalidOperationException("Select a line from this supplier return.");
        var pending = CalculatePendingReplacement(line.Quantity, line.ReplacementReceivedQuantity);
        if (quantity > pending)
            throw new InvalidOperationException($"Replacement quantity exceeds pending quantity. Pending: {pending:0.###}.");
        var movement = new StockMovement
        {
            DocumentNumber = NextStockDocumentNumber(db, receiptDate), MovementType = "Receipt",
            MovementDate = receiptDate.Date, Reference = doc.ReturnNumber,
            Notes = Clean(notes) ?? $"Supplier replacement received against {doc.ReturnNumber}"
        };
        movement.Lines.Add(new StockMovementLine
        {
            ItemId = line.ItemId, ItemCodeSnapshot = line.ItemCodeSnapshot,
            ItemNameSnapshot = line.ItemNameSnapshot, UnitOfMeasureSnapshot = line.UnitOfMeasureSnapshot,
            Quantity = quantity
        });
        line.ReplacementReceivedQuantity += quantity;
        db.StockMovements.Add(movement);
        doc.Status = doc.Lines.All(x => x.ReplacementReceivedQuantity >= x.Quantity)
            ? "Replacement Received" : "Partially Replaced";
        db.SaveChanges();
        tx.Commit();
    }

    public IReadOnlyList<SupplierReturnDetailLine> GetReturnLines(string returnNumber)
    {
        using var db = _factory();
        return db.SupplierReturns.AsNoTracking().Where(x => x.ReturnNumber == returnNumber)
            .SelectMany(x => x.Lines)
            .OrderBy(x => x.Id)
            .Select(x => new SupplierReturnDetailLine(x.Id, x.ItemCodeSnapshot, x.ItemNameSnapshot,
                x.UnitOfMeasureSnapshot, x.Quantity, x.ReplacementReceivedQuantity,
                CalculatePendingReplacement(x.Quantity, x.ReplacementReceivedQuantity)))
            .ToList();
    }

    public void MarkCreditSettled(string returnNumber)
    {
        using var db = _factory();
        var doc = db.SupplierReturns.SingleOrDefault(x => x.ReturnNumber == returnNumber)
            ?? throw new InvalidOperationException("Supplier return was not found.");
        if (doc.ReturnType != "Credit" || doc.Status != "Credit Pending")
            throw new InvalidOperationException("Only a credit return awaiting settlement can be marked settled.");
        doc.Status = "Credit Settled";
        db.SaveChanges();
    }

    public IReadOnlyList<SupplierReturnRegisterRow> GetRegister(string? search = null)
    {
        using var db = _factory();
        var query = db.SupplierReturns.AsNoTracking().Include(x => x.Lines).AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(x => x.ReturnNumber.Contains(term) || x.SupplierNameSnapshot.Contains(term)
                || x.GoodsReceiptNumberSnapshot.Contains(term) || (x.Reference != null && x.Reference.Contains(term)));
        }
        return query.OrderByDescending(x => x.ReturnDate).ThenByDescending(x => x.Id)
            .ToList().Select(x => new SupplierReturnRegisterRow(x.ReturnNumber, x.ReturnDate,
                x.SupplierNameSnapshot, x.GoodsReceiptNumberSnapshot, x.ReturnType, x.Status,
                x.Lines.Count, x.Lines.Sum(y => y.Quantity),
                x.Lines.Sum(y => CalculatePendingReplacement(y.Quantity, y.ReplacementReceivedQuantity)))).ToList();
    }

    private static string NextStockDocumentNumber(UnitFlow360DbContext db, DateTime date)
    {
        var prefix = $"ST-{date:yyyy}-";
        var last = db.StockMovements.Where(x => x.DocumentNumber.StartsWith(prefix))
            .Select(x => x.DocumentNumber).OrderByDescending(x => x).FirstOrDefault();
        var next = 1;
        if (last is not null && int.TryParse(last[prefix.Length..], out var parsed)) next = parsed + 1;
        return prefix + next.ToString("D6");
    }

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
