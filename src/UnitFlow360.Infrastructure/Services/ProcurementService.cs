using Microsoft.EntityFrameworkCore;
using UnitFlow360.Core.Entities;
using UnitFlow360.Infrastructure.Data;

namespace UnitFlow360.Infrastructure.Services;

public sealed record PurchaseOrderLineInput(int ItemId, decimal Quantity, decimal UnitCost);
public sealed record GoodsReceiptLineInput(int PurchaseOrderLineId, decimal AcceptedQuantity, decimal RejectedQuantity, string? RejectionReason);
public sealed record PurchaseOrderRegisterRow(string OrderNumber, DateTime OrderDate, DateTime? ExpectedDate,
    string SupplierCode, string SupplierName, string Status, int LineCount, decimal OrderedLinesValue,
    decimal OrderedQuantity, decimal AcceptedQuantity, decimal PendingQuantity);
public sealed record PurchaseOrderDetailLine(int Id, int ItemId, string ItemCode, string ItemName,
    string Unit, decimal OrderedQuantity, decimal ReceivedQuantity, decimal PendingQuantity, decimal UnitCost);
public sealed record PurchaseOrderDetail(string OrderNumber, DateTime OrderDate, DateTime? ExpectedDate,
    int SupplierId, string SupplierName, string Status, IReadOnlyList<PurchaseOrderDetailLine> Lines);
public sealed record GoodsReceiptRegisterRow(string ReceiptNumber, DateTime ReceiptDate, string PurchaseOrderNumber,
    string SupplierName, string? ChallanNumber, int LineCount, decimal AcceptedQuantity, decimal RejectedQuantity);

public sealed record PurchaseRequestLineInput(int ItemId, decimal RequestedQuantity, string? Purpose = null);
public sealed record PurchaseRequestRegisterRow(string RequestNumber, DateTime RequestDate, DateTime? RequiredByDate,
    string Status, int LineCount, decimal TotalQuantity, string? PurchaseOrderNumber);
public sealed record PurchaseRequestDetailLine(int Id, int ItemId, string ItemCode, string ItemName,
    string Unit, decimal RequestedQuantity, string? Purpose);
public sealed record PurchaseRequestDetail(string RequestNumber, DateTime RequestDate, DateTime? RequiredByDate,
    string Status, string? Notes, string? PurchaseOrderNumber, IReadOnlyList<PurchaseRequestDetailLine> Lines);
public sealed record PurchaseRequestCostInput(int ItemId, decimal UnitCost);

public sealed class ProcurementService
{
    private readonly Func<UnitFlow360DbContext> _contextFactory;
    public ProcurementService() : this(DatabaseBootstrapper.CreateDbContext) { }
    public ProcurementService(Func<UnitFlow360DbContext> contextFactory)
        => _contextFactory = contextFactory ?? throw new ArgumentNullException(nameof(contextFactory));

    public IReadOnlyList<PurchaseRequestRegisterRow> GetPurchaseRequests(string? search = null, string status = "All")
    {
        using var db = _contextFactory();
        var query = db.PurchaseRequests.AsNoTracking().Include(x => x.Lines).AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(x => x.RequestNumber.Contains(term)
                || (x.PurchaseOrderNumber != null && x.PurchaseOrderNumber.Contains(term))
                || x.Lines.Any(line => line.ItemCodeSnapshot.Contains(term) || line.ItemNameSnapshot.Contains(term)));
        }
        if (!string.Equals(status, "All", StringComparison.OrdinalIgnoreCase))
            query = query.Where(x => x.Status == status);
        return query.OrderByDescending(x => x.RequestDate).ThenByDescending(x => x.Id)
            .Select(x => new PurchaseRequestRegisterRow(x.RequestNumber, x.RequestDate, x.RequiredByDate,
                x.Status, x.Lines.Count, x.Lines.Sum(line => line.RequestedQuantity), x.PurchaseOrderNumber))
            .ToList();
    }

    public PurchaseRequestDetail? GetPurchaseRequest(string requestNumber)
    {
        using var db = _contextFactory();
        var request = db.PurchaseRequests.AsNoTracking().Include(x => x.Lines)
            .FirstOrDefault(x => x.RequestNumber == requestNumber);
        return request is null ? null : new PurchaseRequestDetail(request.RequestNumber, request.RequestDate,
            request.RequiredByDate, request.Status, request.Notes, request.PurchaseOrderNumber,
            request.Lines.Select(line => new PurchaseRequestDetailLine(line.Id, line.ItemId, line.ItemCodeSnapshot,
                line.ItemNameSnapshot, line.UnitOfMeasureSnapshot, line.RequestedQuantity, line.Purpose)).ToList());
    }

    public string CreatePurchaseRequest(DateTime requestDate, DateTime? requiredByDate,
        IEnumerable<PurchaseRequestLineInput> lines, string? notes = null)
    {
        ArgumentNullException.ThrowIfNull(lines);
        var requested = lines.ToList();
        if (requested.Count == 0) throw new InvalidOperationException("Add at least one purchase request line.");
        if (requested.Any(x => x.ItemId <= 0 || x.RequestedQuantity <= 0
            || decimal.Round(x.RequestedQuantity, 3) != x.RequestedQuantity))
            throw new InvalidOperationException("Each requested item must have a valid item and a positive quantity with at most 3 decimal places.");
        if (requested.GroupBy(x => x.ItemId).Any(g => g.Count() > 1))
            throw new InvalidOperationException("An item can appear only once in a purchase request.");
        if (requiredByDate.HasValue && requiredByDate.Value.Date < requestDate.Date)
            throw new InvalidOperationException("Required-by date cannot be earlier than request date.");
        if (requested.Any(x => x.Purpose?.Trim().Length > 300))
            throw new InvalidOperationException("Line purpose cannot exceed 300 characters.");

        using var db = _contextFactory();
        var ids = requested.Select(x => x.ItemId).ToList();
        var items = db.Items.Where(x => ids.Contains(x.Id) && x.IsActive).ToDictionary(x => x.Id);
        if (items.Count != ids.Count)
            throw new InvalidOperationException("A purchase request contains an inactive or missing item.");
        var prefix = $"PR-{requestDate:yyyy}-";
        var last = db.PurchaseRequests.Where(x => x.RequestNumber.StartsWith(prefix))
            .Select(x => x.RequestNumber).OrderByDescending(x => x).FirstOrDefault();
        var next = 1;
        if (last is not null && int.TryParse(last[prefix.Length..], out var parsed)) next = parsed + 1;
        var request = new PurchaseRequest
        {
            RequestNumber = prefix + next.ToString("D6"), RequestDate = requestDate.Date,
            RequiredByDate = requiredByDate?.Date, Status = "Draft", Notes = Clean(notes)
        };
        foreach (var line in requested)
        {
            var item = items[line.ItemId];
            request.Lines.Add(new PurchaseRequestLine
            {
                ItemId = item.Id, ItemCodeSnapshot = item.Code, ItemNameSnapshot = item.Name,
                UnitOfMeasureSnapshot = item.UnitOfMeasure, RequestedQuantity = line.RequestedQuantity,
                Purpose = Clean(line.Purpose)
            });
        }
        db.PurchaseRequests.Add(request);
        db.SaveChanges();
        return request.RequestNumber;
    }

    public void SetPurchaseRequestStatus(string requestNumber, string status)
    {
        if (status is not ("Approved" or "Cancelled"))
            throw new InvalidOperationException("Purchase request status must be Approved or Cancelled.");
        using var db = _contextFactory();
        var request = db.PurchaseRequests.FirstOrDefault(x => x.RequestNumber == requestNumber)
            ?? throw new InvalidOperationException("Purchase request was not found.");
        if (request.Status != "Draft")
            throw new InvalidOperationException("Only draft purchase requests can be approved or cancelled.");
        request.Status = status;
        request.UpdatedAtUtc = DateTime.UtcNow;
        db.SaveChanges();
    }

    public string ConvertApprovedRequestToPurchaseOrder(string requestNumber, int supplierId,
        DateTime orderDate, DateTime? expectedDate, IEnumerable<PurchaseRequestCostInput> costs,
        string? supplierReference = null, string? notes = null)
    {
        using var db = _contextFactory();
        using var transaction = db.Database.BeginTransaction();
        var orderNumber = ConvertApprovedRequestToPurchaseOrder(db, requestNumber, supplierId,
            orderDate, expectedDate, costs, supplierReference, notes);
        transaction.Commit();
        return orderNumber;
    }

    // Allows a caller to include purchase-order creation in a larger atomic workflow.
    // The caller owns the DbContext and transaction.
    public string ConvertApprovedRequestToPurchaseOrder(UnitFlow360DbContext db, string requestNumber, int supplierId,
        DateTime orderDate, DateTime? expectedDate, IEnumerable<PurchaseRequestCostInput> costs,
        string? supplierReference = null, string? notes = null)
    {
        ArgumentNullException.ThrowIfNull(db);
        ArgumentNullException.ThrowIfNull(costs);
        var requestedCosts = costs.ToList();
        if (requestedCosts.Any(x => x.UnitCost < 0 || decimal.Round(x.UnitCost, 2) != x.UnitCost)
            || requestedCosts.GroupBy(x => x.ItemId).Any(g => g.Count() > 1))
            throw new InvalidOperationException("Each item must have one non-negative unit cost with at most 2 decimal places.");

        var request = db.PurchaseRequests.Include(x => x.Lines)
            .FirstOrDefault(x => x.RequestNumber == requestNumber)
            ?? throw new InvalidOperationException("Purchase request was not found.");
        if (request.Status != "Approved")
            throw new InvalidOperationException("Only approved purchase requests can be converted to a purchase order.");
        if (request.PurchaseOrderNumber is not null)
            throw new InvalidOperationException("This purchase request has already been converted.");
        if (expectedDate.HasValue && expectedDate.Value.Date < orderDate.Date)
            throw new InvalidOperationException("Expected date cannot be earlier than purchase order date.");
        var supplier = db.Suppliers.FirstOrDefault(x => x.Id == supplierId && x.IsActive)
            ?? throw new InvalidOperationException("Select an active supplier.");
        var costMap = requestedCosts.ToDictionary(x => x.ItemId, x => x.UnitCost);
        var itemIds = request.Lines.Select(x => x.ItemId).ToHashSet();
        if (costMap.Count != itemIds.Count || !itemIds.SetEquals(costMap.Keys))
            throw new InvalidOperationException("Enter exactly one unit cost for every requested item.");

        var prefix = $"PO-{orderDate:yyyy}-";
        var last = db.PurchaseOrders.Where(x => x.OrderNumber.StartsWith(prefix)).Select(x => x.OrderNumber)
            .OrderByDescending(x => x).FirstOrDefault();
        var next = 1;
        if (last is not null && int.TryParse(last[prefix.Length..], out var parsed)) next = parsed + 1;
        var order = new PurchaseOrder
        {
            OrderNumber = prefix + next.ToString("D6"), OrderDate = orderDate.Date,
            ExpectedDate = expectedDate?.Date, SupplierId = supplier.Id,
            SupplierCodeSnapshot = supplier.Code, SupplierNameSnapshot = supplier.Name,
            Status = "Draft", SupplierReference = Clean(supplierReference),
            Notes = Clean(notes) ?? $"Created from purchase request {request.RequestNumber}"
        };
        foreach (var line in request.Lines)
            order.Lines.Add(new PurchaseOrderLine
            {
                ItemId = line.ItemId, ItemCodeSnapshot = line.ItemCodeSnapshot,
                ItemNameSnapshot = line.ItemNameSnapshot, UnitOfMeasureSnapshot = line.UnitOfMeasureSnapshot,
                OrderedQuantity = line.RequestedQuantity, UnitCost = costMap[line.ItemId]
            });
        db.PurchaseOrders.Add(order);
        request.Status = "Converted";
        request.PurchaseOrderNumber = order.OrderNumber;
        request.UpdatedAtUtc = DateTime.UtcNow;
        db.SaveChanges();
        return order.OrderNumber;
    }

    public IReadOnlyList<PurchaseOrderRegisterRow> GetPurchaseOrders(string? search = null, string status = "All")
    {
        using var db = _contextFactory();
        var query = db.PurchaseOrders.AsNoTracking().Include(x => x.Lines).AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(x => x.OrderNumber.Contains(term) || x.SupplierNameSnapshot.Contains(term)
                || x.SupplierCodeSnapshot.Contains(term) || (x.SupplierReference != null && x.SupplierReference.Contains(term)));
        }
        if (!string.Equals(status, "All", StringComparison.OrdinalIgnoreCase))
            query = query.Where(x => x.Status == status);
        var orders = query.OrderByDescending(x => x.OrderDate).ThenByDescending(x => x.Id).ToList();
        var lineIds = orders.SelectMany(x => x.Lines).Select(x => x.Id).ToList();
        var received = db.GoodsReceiptLines.AsNoTracking().Where(x => lineIds.Contains(x.PurchaseOrderLineId))
            .GroupBy(x => x.PurchaseOrderLineId).Select(g => new { Id = g.Key, Qty = g.Sum(y => y.AcceptedQuantity) })
            .ToDictionary(x => x.Id, x => x.Qty);
        return orders.Select(x =>
        {
            var orderedQty = x.Lines.Sum(y => y.OrderedQuantity);
            var acceptedQty = x.Lines.Sum(y => received.GetValueOrDefault(y.Id));
            return new PurchaseOrderRegisterRow(x.OrderNumber, x.OrderDate, x.ExpectedDate,
                x.SupplierCodeSnapshot, x.SupplierNameSnapshot, x.Status, x.Lines.Count,
                x.Lines.Sum(y => y.OrderedQuantity * y.UnitCost), orderedQty, acceptedQty,
                Math.Max(0, orderedQty - acceptedQty));
        }).ToList();
    }

    public PurchaseOrderDetail? GetPurchaseOrder(string orderNumber)
    {
        using var db = _contextFactory();
        var order = db.PurchaseOrders.AsNoTracking().Include(x => x.Lines)
            .FirstOrDefault(x => x.OrderNumber == orderNumber);
        if (order is null) return null;
        var ids = order.Lines.Select(x => x.Id).ToList();
        var received = db.GoodsReceiptLines.AsNoTracking().Where(x => ids.Contains(x.PurchaseOrderLineId))
            .GroupBy(x => x.PurchaseOrderLineId).Select(g => new { Id = g.Key, Qty = g.Sum(y => y.AcceptedQuantity) })
            .ToDictionary(x => x.Id, x => x.Qty);
        var lines = order.Lines.Select(x =>
        {
            var qty = received.GetValueOrDefault(x.Id);
            return new PurchaseOrderDetailLine(x.Id, x.ItemId, x.ItemCodeSnapshot, x.ItemNameSnapshot,
                x.UnitOfMeasureSnapshot, x.OrderedQuantity, qty, Math.Max(0, x.OrderedQuantity - qty), x.UnitCost);
        }).ToList();
        return new PurchaseOrderDetail(order.OrderNumber, order.OrderDate, order.ExpectedDate,
            order.SupplierId, order.SupplierNameSnapshot, order.Status, lines);
    }

    public string CreateDraftPurchaseOrder(int supplierId, DateTime orderDate, DateTime? expectedDate,
        IEnumerable<PurchaseOrderLineInput> lines, string? supplierReference = null, string? notes = null)
    {
        ArgumentNullException.ThrowIfNull(lines);
        var requested = lines.ToList();
        if (requested.Count == 0) throw new InvalidOperationException("Add at least one purchase order line.");
        if (requested.Any(x => x.Quantity <= 0 || decimal.Round(x.Quantity, 3) != x.Quantity))
            throw new InvalidOperationException("Each ordered quantity must be positive and have at most 3 decimal places.");
        if (requested.Any(x => x.UnitCost < 0 || decimal.Round(x.UnitCost, 2) != x.UnitCost))
            throw new InvalidOperationException("Unit cost cannot be negative and can have at most 2 decimal places.");
        if (requested.GroupBy(x => x.ItemId).Any(g => g.Count() > 1))
            throw new InvalidOperationException("An item can appear only once in a purchase order.");
        if (expectedDate.HasValue && expectedDate.Value.Date < orderDate.Date)
            throw new InvalidOperationException("Expected date cannot be earlier than purchase order date.");

        using var db = _contextFactory();
        var supplier = db.Suppliers.FirstOrDefault(x => x.Id == supplierId && x.IsActive)
            ?? throw new InvalidOperationException("Select an active supplier.");
        var itemIds = requested.Select(x => x.ItemId).ToList();
        var items = db.Items.Where(x => itemIds.Contains(x.Id) && x.IsActive).ToDictionary(x => x.Id);
        if (items.Count != itemIds.Count) throw new InvalidOperationException("A purchase order line contains an inactive or missing item.");
        var prefix = $"PO-{orderDate:yyyy}-";
        var last = db.PurchaseOrders.Where(x => x.OrderNumber.StartsWith(prefix)).Select(x => x.OrderNumber)
            .OrderByDescending(x => x).FirstOrDefault();
        var next = 1;
        if (last is not null && int.TryParse(last[prefix.Length..], out var parsed)) next = parsed + 1;
        var order = new PurchaseOrder
        {
            OrderNumber = prefix + next.ToString("D6"), OrderDate = orderDate.Date,
            ExpectedDate = expectedDate?.Date, SupplierId = supplier.Id,
            SupplierCodeSnapshot = supplier.Code, SupplierNameSnapshot = supplier.Name,
            Status = "Draft", SupplierReference = Clean(supplierReference), Notes = Clean(notes)
        };
        foreach (var line in requested)
        {
            var item = items[line.ItemId];
            order.Lines.Add(new PurchaseOrderLine
            {
                ItemId = item.Id, ItemCodeSnapshot = item.Code, ItemNameSnapshot = item.Name,
                UnitOfMeasureSnapshot = item.UnitOfMeasure, OrderedQuantity = line.Quantity, UnitCost = line.UnitCost
            });
        }
        db.PurchaseOrders.Add(order);
        db.SaveChanges();
        return order.OrderNumber;
    }

    public void ConfirmPurchaseOrder(string orderNumber)
    {
        using var db = _contextFactory();
        var order = db.PurchaseOrders.Include(x => x.Lines).FirstOrDefault(x => x.OrderNumber == orderNumber)
            ?? throw new InvalidOperationException("Purchase order was not found.");
        if (order.Status != "Draft") throw new InvalidOperationException("Only draft purchase orders can be confirmed.");
        if (order.Lines.Count == 0) throw new InvalidOperationException("A purchase order must contain at least one line.");
        order.Status = "Ordered";
        order.UpdatedAtUtc = DateTime.UtcNow;
        db.SaveChanges();
    }

    public string ReceiveGoods(string orderNumber, DateTime receiptDate,
        IEnumerable<GoodsReceiptLineInput> receiptLines, string? challanNumber = null, string? notes = null)
    {
        ArgumentNullException.ThrowIfNull(receiptLines);
        var requested = receiptLines.ToList();
        if (requested.Count == 0) throw new InvalidOperationException("Add at least one receipt line.");
        if (requested.Any(x => x.AcceptedQuantity < 0 || x.RejectedQuantity < 0
            || decimal.Round(x.AcceptedQuantity, 3) != x.AcceptedQuantity
            || decimal.Round(x.RejectedQuantity, 3) != x.RejectedQuantity
            || x.AcceptedQuantity + x.RejectedQuantity <= 0))
            throw new InvalidOperationException("Accepted and rejected quantities must be non-negative, with a positive total and maximum 3 decimal places.");
        if (requested.GroupBy(x => x.PurchaseOrderLineId).Any(g => g.Count() > 1))
            throw new InvalidOperationException("A purchase order line can appear only once in a receipt.");

        using var db = _contextFactory();
        using var transaction = db.Database.BeginTransaction();
        var order = db.PurchaseOrders.Include(x => x.Lines).FirstOrDefault(x => x.OrderNumber == orderNumber)
            ?? throw new InvalidOperationException("Purchase order was not found.");
        if (order.Status is not ("Ordered" or "PartiallyReceived"))
            throw new InvalidOperationException("Only confirmed purchase orders can receive goods.");
        var lineIds = order.Lines.Select(x => x.Id).ToList();
        var prior = db.GoodsReceiptLines.Where(x => lineIds.Contains(x.PurchaseOrderLineId))
            .GroupBy(x => x.PurchaseOrderLineId)
            .Select(g => new { Id = g.Key, Qty = g.Sum(y => y.AcceptedQuantity) })
            .ToDictionary(x => x.Id, x => x.Qty);
        var orderLines = order.Lines.ToDictionary(x => x.Id);
        foreach (var line in requested)
        {
            if (!orderLines.TryGetValue(line.PurchaseOrderLineId, out var poLine))
                throw new InvalidOperationException("A receipt line does not belong to the selected purchase order.");
            var remaining = poLine.OrderedQuantity - prior.GetValueOrDefault(poLine.Id);
            if (line.AcceptedQuantity > remaining)
                throw new InvalidOperationException($"Accepted quantity exceeds pending quantity for {poLine.ItemCodeSnapshot}. Pending: {remaining:0.###}.");
            if (line.RejectedQuantity > remaining - line.AcceptedQuantity)
                throw new InvalidOperationException($"Accepted plus rejected quantity exceeds pending quantity for {poLine.ItemCodeSnapshot}.");
        }
        var prefix = $"GRN-{receiptDate:yyyy}-";
        var last = db.GoodsReceipts.Where(x => x.ReceiptNumber.StartsWith(prefix)).Select(x => x.ReceiptNumber)
            .OrderByDescending(x => x).FirstOrDefault();
        var next = 1;
        if (last is not null && int.TryParse(last[prefix.Length..], out var parsed)) next = parsed + 1;
        var receipt = new GoodsReceipt
        {
            ReceiptNumber = prefix + next.ToString("D6"), ReceiptDate = receiptDate.Date,
            PurchaseOrderId = order.Id, PurchaseOrderNumberSnapshot = order.OrderNumber,
            SupplierId = order.SupplierId, SupplierNameSnapshot = order.SupplierNameSnapshot,
            SupplierChallanNumber = Clean(challanNumber), Notes = Clean(notes), Status = "Posted"
        };
        var stockMovement = new StockMovement
        {
            DocumentNumber = NextStockDocumentNumber(db, receiptDate), MovementType = "Receipt",
            MovementDate = receiptDate.Date, Reference = receipt.ReceiptNumber,
            Notes = $"Goods received against {order.OrderNumber}"
        };
        foreach (var line in requested)
        {
            var poLine = orderLines[line.PurchaseOrderLineId];
            receipt.Lines.Add(new GoodsReceiptLine
            {
                PurchaseOrderLineId = poLine.Id, ItemId = poLine.ItemId,
                ItemCodeSnapshot = poLine.ItemCodeSnapshot, ItemNameSnapshot = poLine.ItemNameSnapshot,
                UnitOfMeasureSnapshot = poLine.UnitOfMeasureSnapshot, AcceptedQuantity = line.AcceptedQuantity,
                RejectedQuantity = line.RejectedQuantity, RejectionReason = Clean(line.RejectionReason)
            });
            if (line.AcceptedQuantity > 0)
                stockMovement.Lines.Add(new StockMovementLine
                {
                    ItemId = poLine.ItemId, ItemCodeSnapshot = poLine.ItemCodeSnapshot,
                    ItemNameSnapshot = poLine.ItemNameSnapshot, UnitOfMeasureSnapshot = poLine.UnitOfMeasureSnapshot,
                    Quantity = line.AcceptedQuantity
                });
        }
        db.GoodsReceipts.Add(receipt);
        if (stockMovement.Lines.Count > 0) db.StockMovements.Add(stockMovement);
        db.SaveChanges();
        var newReceived = db.GoodsReceiptLines.Where(x => lineIds.Contains(x.PurchaseOrderLineId))
            .GroupBy(x => x.PurchaseOrderLineId).Select(g => new { Id = g.Key, Qty = g.Sum(y => y.AcceptedQuantity) })
            .ToDictionary(x => x.Id, x => x.Qty);
        order.Status = order.Lines.All(x => newReceived.GetValueOrDefault(x.Id) >= x.OrderedQuantity)
            ? "Received" : "PartiallyReceived";
        order.UpdatedAtUtc = DateTime.UtcNow;

        // Keep every supplier return linked to this replacement PO in sync with
        // the actual accepted receipt progress. Rejected quantities do not count
        // as replacement fulfilment.
        var linkedReturns = db.SupplierMaterialReturns
            .Where(x => x.SupplierId == order.SupplierId
                && x.ReplacementPurchaseOrderNumber == order.OrderNumber
                && x.Status == "Posted")
            .ToList();
        var hasAcceptedReplacementQuantity = newReceived.Values.Any(x => x > 0);
        foreach (var supplierReturn in linkedReturns)
        {
            supplierReturn.ReplacementStatus = order.Status == "Received"
                ? "Received"
                : hasAcceptedReplacementQuantity ? "PartiallyReceived" : "Ordered";
        }

        db.SaveChanges();
        transaction.Commit();
        return receipt.ReceiptNumber;
    }

    public IReadOnlyList<GoodsReceiptRegisterRow> GetGoodsReceipts(string? search = null)
    {
        using var db = _contextFactory();
        var query = db.GoodsReceipts.AsNoTracking().Include(x => x.Lines).AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(x => x.ReceiptNumber.Contains(term) || x.PurchaseOrderNumberSnapshot.Contains(term)
                || x.SupplierNameSnapshot.Contains(term) || (x.SupplierChallanNumber != null && x.SupplierChallanNumber.Contains(term)));
        }
        return query.OrderByDescending(x => x.ReceiptDate).ThenByDescending(x => x.Id)
            .Select(x => new GoodsReceiptRegisterRow(x.ReceiptNumber, x.ReceiptDate,
                x.PurchaseOrderNumberSnapshot, x.SupplierNameSnapshot, x.SupplierChallanNumber,
                x.Lines.Count, x.Lines.Sum(y => y.AcceptedQuantity), x.Lines.Sum(y => y.RejectedQuantity))).ToList();
    }

    private static string NextStockDocumentNumber(UnitFlow360DbContext db, DateTime date)
    {
        var prefix = $"ST-{date:yyyy}-";
        var last = db.StockMovements.Where(x => x.DocumentNumber.StartsWith(prefix)).Select(x => x.DocumentNumber)
            .OrderByDescending(x => x).FirstOrDefault();
        var next = 1;
        if (last is not null && int.TryParse(last[prefix.Length..], out var parsed)) next = parsed + 1;
        return prefix + next.ToString("D6");
    }

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
