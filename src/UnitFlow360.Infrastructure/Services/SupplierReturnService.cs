using Microsoft.EntityFrameworkCore;
using UnitFlow360.Core.Entities;
using UnitFlow360.Infrastructure.Data;

namespace UnitFlow360.Infrastructure.Services;

public sealed record SupplierReturnLineInput(int GoodsReceiptLineId, decimal Quantity, string Reason);
public sealed record SupplierReturnableLine(int GoodsReceiptLineId, string ReceiptNumber, string PurchaseOrderNumber,
    int ItemId, string ItemCode, string ItemName, string Unit, decimal AcceptedQuantity,
    decimal PreviouslyReturned, decimal PendingReturn);
public sealed record SupplierReturnRegisterRow(string ReturnNumber, DateTime ReturnDate, int SupplierId, string SupplierName,
    string Status, string ReplacementStatus, string? ReplacementPurchaseOrderNumber, int LineCount, decimal TotalQuantity);

public sealed class SupplierReturnService
{
    private readonly Func<UnitFlow360DbContext> _factory;
    public SupplierReturnService() : this(DatabaseBootstrapper.CreateDbContext) { }
    public SupplierReturnService(Func<UnitFlow360DbContext> factory) => _factory = factory;

    public IReadOnlyList<SupplierReturnableLine> GetReturnableLines(int supplierId)
    {
        using var db = _factory();
        var receiptLines = db.GoodsReceiptLines.AsNoTracking().Include(x => x.GoodsReceipt)
            .Where(x => x.GoodsReceipt!.SupplierId == supplierId && x.GoodsReceipt.Status == "Posted"
                && x.AcceptedQuantity > 0).ToList();
        var ids = receiptLines.Select(x => x.Id).ToList();
        var prior = db.SupplierMaterialReturnLines.AsNoTracking().Where(x => ids.Contains(x.GoodsReceiptLineId))
            .GroupBy(x => x.GoodsReceiptLineId).Select(g => new { Id = g.Key, Qty = g.Sum(y => y.Quantity) })
            .ToDictionary(x => x.Id, x => x.Qty);
        return receiptLines.Select(x => new SupplierReturnableLine(x.Id, x.GoodsReceipt!.ReceiptNumber,
            x.GoodsReceipt.PurchaseOrderNumberSnapshot, x.ItemId, x.ItemCodeSnapshot, x.ItemNameSnapshot,
            x.UnitOfMeasureSnapshot, x.AcceptedQuantity, prior.GetValueOrDefault(x.Id),
            Math.Max(0m, x.AcceptedQuantity - prior.GetValueOrDefault(x.Id))))
            .Where(x => x.PendingReturn > 0).OrderBy(x => x.ReceiptNumber).ThenBy(x => x.ItemCode).ToList();
    }

    public string CreateAndPostReturn(int supplierId, DateTime returnDate,
        IEnumerable<SupplierReturnLineInput> lines, string? supplierReference = null, string? notes = null)
    {
        ArgumentNullException.ThrowIfNull(lines);
        var inputs = lines.ToList();
        if (inputs.Count == 0) throw new InvalidOperationException("Add at least one item to return.");
        if (inputs.Any(x => x.GoodsReceiptLineId <= 0 || x.Quantity <= 0
            || decimal.Round(x.Quantity, 3) != x.Quantity || string.IsNullOrWhiteSpace(x.Reason)
            || x.Reason.Trim().Length > 300))
            throw new InvalidOperationException("Return quantities must be positive (up to 3 decimals) and every line needs a reason.");
        if (inputs.GroupBy(x => x.GoodsReceiptLineId).Any(g => g.Count() > 1))
            throw new InvalidOperationException("A goods-receipt line can appear only once in a supplier return.");

        using var db = _factory();
        using var tx = db.Database.BeginTransaction();
        var supplier = db.Suppliers.SingleOrDefault(x => x.Id == supplierId && x.IsActive)
            ?? throw new InvalidOperationException("Select an active supplier.");
        var ids = inputs.Select(x => x.GoodsReceiptLineId).ToList();
        var source = db.GoodsReceiptLines.Include(x => x.GoodsReceipt)
            .Where(x => ids.Contains(x.Id)).ToList();
        if (source.Count != ids.Count || source.Any(x => x.GoodsReceipt!.SupplierId != supplierId
            || x.GoodsReceipt.Status != "Posted" || x.AcceptedQuantity <= 0))
            throw new InvalidOperationException("Every returned line must be an accepted item from a posted receipt for the selected supplier.");
        var prior = db.SupplierMaterialReturnLines.Where(x => ids.Contains(x.GoodsReceiptLineId))
            .GroupBy(x => x.GoodsReceiptLineId).Select(g => new { Id = g.Key, Qty = g.Sum(y => y.Quantity) })
            .ToDictionary(x => x.Id, x => x.Qty);
        var map = source.ToDictionary(x => x.Id);
        foreach (var input in inputs)
        {
            var pending = map[input.GoodsReceiptLineId].AcceptedQuantity - prior.GetValueOrDefault(input.GoodsReceiptLineId);
            if (input.Quantity > pending)
                throw new InvalidOperationException($"Return quantity exceeds accepted quantity available for {map[input.GoodsReceiptLineId].ItemCodeSnapshot}. Returnable: {pending:0.###}.");
        }

        var itemIds = source.Select(x => x.ItemId).Distinct().ToList();
        var stockLines = db.StockMovementLines.AsNoTracking().Where(x => itemIds.Contains(x.ItemId))
            .Select(x => new { x.ItemId, x.Quantity, Type = x.StockMovement!.MovementType }).ToList();
        var onHand = stockLines.GroupBy(x => x.ItemId).ToDictionary(g => g.Key,
            g => g.Sum(x => x.Type is "Opening" or "Receipt" or "Adjustment" ? x.Quantity
                : x.Type is "Issue" or "AdjustmentOut" ? -x.Quantity : 0m));
        var requestedByItem = inputs.GroupBy(x => map[x.GoodsReceiptLineId].ItemId)
            .ToDictionary(g => g.Key, g => g.Sum(x => x.Quantity));
        foreach (var request in requestedByItem)
            if (request.Value > onHand.GetValueOrDefault(request.Key))
                throw new InvalidOperationException($"Supplier return would make stock negative for item ID {request.Key}. On hand: {onHand.GetValueOrDefault(request.Key):0.###}.");

        var prefix = $"SRT-{returnDate:yyyy}-";
        var last = db.SupplierMaterialReturns.Where(x => x.ReturnNumber.StartsWith(prefix))
            .Select(x => x.ReturnNumber).OrderByDescending(x => x).FirstOrDefault();
        var next = 1;
        if (last is not null && int.TryParse(last[prefix.Length..], out var parsed)) next = parsed + 1;
        var number = prefix + next.ToString("D6");
        var doc = new SupplierMaterialReturn
        {
            ReturnNumber = number, ReturnDate = returnDate.Date, SupplierId = supplier.Id,
            SupplierCodeSnapshot = supplier.Code, SupplierNameSnapshot = supplier.Name,
            SupplierReference = Clean(supplierReference), Notes = Clean(notes), Status = "Posted",
            ReplacementStatus = "Pending"
        };
        var stockMovement = new StockMovement
        {
            DocumentNumber = NextStockDocumentNumber(db, returnDate), MovementType = "Issue",
            MovementDate = returnDate.Date, Reference = number,
            Notes = $"Supplier return {number}; source goods receipt quantities reversed"
        };
        foreach (var input in inputs)
        {
            var line = map[input.GoodsReceiptLineId];
            doc.Lines.Add(new SupplierMaterialReturnLine
            {
                GoodsReceiptLineId = line.Id, ItemId = line.ItemId, ItemCodeSnapshot = line.ItemCodeSnapshot,
                ItemNameSnapshot = line.ItemNameSnapshot, UnitOfMeasureSnapshot = line.UnitOfMeasureSnapshot,
                Quantity = input.Quantity, Reason = input.Reason.Trim()
            });
            stockMovement.Lines.Add(new StockMovementLine
            {
                ItemId = line.ItemId, ItemCodeSnapshot = line.ItemCodeSnapshot,
                ItemNameSnapshot = line.ItemNameSnapshot, UnitOfMeasureSnapshot = line.UnitOfMeasureSnapshot,
                Quantity = input.Quantity
            });
        }
        db.SupplierMaterialReturns.Add(doc);
        db.StockMovements.Add(stockMovement);
        db.SaveChanges();
        tx.Commit();
        return number;
    }

    public void LinkReplacementPurchaseOrder(string returnNumber, string purchaseOrderNumber)
    {
        if (string.IsNullOrWhiteSpace(purchaseOrderNumber))
            throw new InvalidOperationException("Enter the replacement purchase order number.");
        using var db = _factory();
        var doc = db.SupplierMaterialReturns.Include(x => x.Lines)
            .SingleOrDefault(x => x.ReturnNumber == returnNumber)
            ?? throw new InvalidOperationException("Supplier return was not found.");
        if (doc.Status != "Posted" || doc.ReplacementStatus != "Pending")
            throw new InvalidOperationException("Only a posted return awaiting replacement can be linked.");
        var po = db.PurchaseOrders.Include(x => x.Lines)
            .SingleOrDefault(x => x.OrderNumber == purchaseOrderNumber.Trim())
            ?? throw new InvalidOperationException("Replacement purchase order was not found.");
        if (po.SupplierId != doc.SupplierId)
            throw new InvalidOperationException("Replacement purchase order must belong to the same supplier.");
        if (po.Status is not ("Ordered" or "PartiallyReceived" or "Received"))
            throw new InvalidOperationException("Confirm the replacement purchase order before linking it.");

        var orderedByItem = po.Lines.GroupBy(x => x.ItemId)
            .ToDictionary(g => g.Key, g => g.Sum(x => x.OrderedQuantity));
        var alreadyLinked = db.SupplierMaterialReturnLines.AsNoTracking()
            .Where(x => x.SupplierMaterialReturn != null
                && x.SupplierMaterialReturn.Status == "Posted"
                && x.SupplierMaterialReturn.ReplacementPurchaseOrderNumber == po.OrderNumber)
            .GroupBy(x => x.ItemId)
            .Select(g => new { ItemId = g.Key, Quantity = g.Sum(x => x.Quantity) })
            .ToDictionary(x => x.ItemId, x => x.Quantity);
        var requiredByItem = doc.Lines.GroupBy(x => x.ItemId)
            .ToDictionary(g => g.Key, g => g.Sum(x => x.Quantity));
        foreach (var required in requiredByItem)
        {
            var totalRequired = required.Value + alreadyLinked.GetValueOrDefault(required.Key);
            if (totalRequired > orderedByItem.GetValueOrDefault(required.Key))
                throw new InvalidOperationException($"Replacement purchase order does not cover the returned quantity for item ID {required.Key}. Required: {totalRequired:0.###}; ordered: {orderedByItem.GetValueOrDefault(required.Key):0.###}.");
        }

        var poLineIds = po.Lines.Select(x => x.Id).ToList();
        var acceptedByLine = db.GoodsReceiptLines.AsNoTracking().Include(x => x.GoodsReceipt)
            .Where(x => poLineIds.Contains(x.PurchaseOrderLineId)
                && x.GoodsReceipt != null && x.GoodsReceipt.Status == "Posted")
            .GroupBy(x => x.PurchaseOrderLineId)
            .ToDictionary(g => g.Key, g => g.Sum(x => x.AcceptedQuantity));
        var fullyReceived = po.Lines.All(x => acceptedByLine.GetValueOrDefault(x.Id) >= x.OrderedQuantity);
        var partiallyReceived = acceptedByLine.Values.Any(x => x > 0);
        doc.ReplacementPurchaseOrderNumber = po.OrderNumber;
        doc.ReplacementStatus = fullyReceived ? "Received"
            : partiallyReceived ? "PartiallyReceived" : "Ordered";
        db.SaveChanges();
    }

    public IReadOnlyList<SupplierReturnRegisterRow> GetRegister(string? search = null)
    {
        using var db = _factory();
        var query = db.SupplierMaterialReturns.AsNoTracking().Include(x => x.Lines).AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(x => x.ReturnNumber.Contains(term) || x.SupplierNameSnapshot.Contains(term)
                || (x.SupplierReference != null && x.SupplierReference.Contains(term))
                || (x.ReplacementPurchaseOrderNumber != null && x.ReplacementPurchaseOrderNumber.Contains(term)));
        }
        return query.OrderByDescending(x => x.ReturnDate).ThenByDescending(x => x.Id).ToList()
            .Select(x => new SupplierReturnRegisterRow(x.ReturnNumber, x.ReturnDate, x.SupplierId, x.SupplierNameSnapshot,
                x.Status, x.ReplacementStatus, x.ReplacementPurchaseOrderNumber, x.Lines.Count,
                x.Lines.Sum(y => y.Quantity))).ToList();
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