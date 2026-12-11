using Microsoft.EntityFrameworkCore;
using UnitFlow360.Infrastructure.Data;

namespace UnitFlow360.Infrastructure.Services;

public sealed record SupplierPurchaseSummary(int SupplierId, string SupplierCode, string SupplierName,
    int PurchaseOrderCount, decimal OrderedQuantity, decimal AcceptedQuantity, decimal PendingQuantity,
    decimal OrderedValue, DateTime? LastOrderDate);
public sealed record ItemPurchaseHistoryRow(int ItemId, string ItemCode, string ItemName, string Unit,
    int PurchaseOrderCount, decimal OrderedQuantity, decimal AcceptedQuantity, decimal RejectedQuantity,
    decimal PendingQuantity, decimal AverageUnitCost, decimal LastUnitCost, DateTime? LastPurchaseDate);
public sealed record OverduePurchaseOrderRow(string OrderNumber, DateTime OrderDate, DateTime ExpectedDate,
    string SupplierCode, string SupplierName, int PendingLines, decimal PendingQuantity,
    decimal PendingValue, int DaysOverdue);
public sealed record MonthlyPurchaseSummary(int Year, int Month, int PurchaseOrderCount,
    decimal OrderedValue, decimal AcceptedQuantity, decimal RejectedQuantity);
public sealed record ProcurementDashboardSummary(int OpenPurchaseOrders, int OverduePurchaseOrders,
    decimal TotalPendingQuantity, decimal TotalPendingValue, decimal CurrentMonthOrderedValue,
    decimal CurrentMonthAcceptedQuantity, decimal CurrentMonthRejectedQuantity);

public sealed class ProcurementAnalyticsService
{
    private readonly Func<UnitFlow360DbContext> _contextFactory;
    public ProcurementAnalyticsService() : this(DatabaseBootstrapper.CreateDbContext) { }
    public ProcurementAnalyticsService(Func<UnitFlow360DbContext> contextFactory)
        => _contextFactory = contextFactory ?? throw new ArgumentNullException(nameof(contextFactory));

    public ProcurementDashboardSummary GetDashboard(DateTime asOfDate)
    {
        using var db = _contextFactory();
        var orders = db.PurchaseOrders.AsNoTracking().Include(x => x.Lines)
            .Where(x => (x.Status == "Ordered" || x.Status == "PartiallyReceived" || x.Status == "Received")).ToList();
        var receipts = db.GoodsReceiptLines.AsNoTracking().Include(x => x.GoodsReceipt)
            .Where(x => x.GoodsReceipt != null && x.GoodsReceipt.Status == "Posted").ToList();
        var acceptedByLine = receipts.GroupBy(x => x.PurchaseOrderLineId)
            .ToDictionary(g => g.Key, g => g.Sum(x => x.AcceptedQuantity));
        var open = orders.Where(x => x.Status is "Ordered" or "PartiallyReceived").ToList();
        var pendingLines = open.SelectMany(x => x.Lines).Select(x => new
        {
            Line = x,
            Pending = Math.Max(0m, x.OrderedQuantity - acceptedByLine.GetValueOrDefault(x.Id))
        }).Where(x => x.Pending > 0).ToList();
        var monthStart = new DateTime(asOfDate.Year, asOfDate.Month, 1);
        var monthReceipts = receipts.Where(x => x.GoodsReceipt != null
            && x.GoodsReceipt.ReceiptDate >= monthStart && x.GoodsReceipt.ReceiptDate <= asOfDate.Date).ToList();
        return new ProcurementDashboardSummary(open.Count,
            open.Count(x => x.ExpectedDate.HasValue && x.ExpectedDate.Value.Date < asOfDate.Date
                && x.Lines.Any(l => l.OrderedQuantity > acceptedByLine.GetValueOrDefault(l.Id))),
            pendingLines.Sum(x => x.Pending),
            pendingLines.Sum(x => x.Pending * x.Line.UnitCost),
            orders.Where(x => x.OrderDate >= monthStart && x.OrderDate <= asOfDate.Date)
                .SelectMany(x => x.Lines).Sum(x => x.OrderedQuantity * x.UnitCost),
            monthReceipts.Sum(x => x.AcceptedQuantity), monthReceipts.Sum(x => x.RejectedQuantity));
    }

    public IReadOnlyList<SupplierPurchaseSummary> GetSupplierSummary(DateTime? fromDate = null, DateTime? toDate = null, string? search = null)
    {
        using var db = _contextFactory();
        var query = db.PurchaseOrders.AsNoTracking().Include(x => x.Lines)
            .Where(x => x.Status == "Ordered" || x.Status == "PartiallyReceived" || x.Status == "Received").AsQueryable();
        if (fromDate.HasValue) query = query.Where(x => x.OrderDate >= fromDate.Value.Date);
        if (toDate.HasValue) query = query.Where(x => x.OrderDate < toDate.Value.Date.AddDays(1));
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(x => x.SupplierNameSnapshot.Contains(term) || x.SupplierCodeSnapshot.Contains(term));
        }
        var orders = query.ToList();
        var lineIds = orders.SelectMany(x => x.Lines).Select(x => x.Id).ToList();
        var accepted = db.GoodsReceiptLines.AsNoTracking().Include(x => x.GoodsReceipt)
            .Where(x => lineIds.Contains(x.PurchaseOrderLineId) && x.GoodsReceipt != null && x.GoodsReceipt.Status == "Posted")
            .GroupBy(x => x.PurchaseOrderLineId).ToDictionary(g => g.Key, g => g.Sum(y => y.AcceptedQuantity));
        return orders.GroupBy(x => new { x.SupplierId, x.SupplierCodeSnapshot, x.SupplierNameSnapshot })
            .Select(g =>
            {
                var lines = g.SelectMany(x => x.Lines).ToList();
                var ordered = lines.Sum(x => x.OrderedQuantity);
                var received = lines.Sum(x => accepted.GetValueOrDefault(x.Id));
                return new SupplierPurchaseSummary(g.Key.SupplierId, g.Key.SupplierCodeSnapshot, g.Key.SupplierNameSnapshot,
                    g.Count(), ordered, received, Math.Max(0, ordered - received),
                    lines.Sum(x => x.OrderedQuantity * x.UnitCost), g.Max(x => (DateTime?)x.OrderDate));
            }).OrderByDescending(x => x.OrderedValue).ToList();
    }

    public IReadOnlyList<ItemPurchaseHistoryRow> GetItemPurchaseHistory(DateTime? fromDate = null, DateTime? toDate = null, string? search = null)
    {
        using var db = _contextFactory();
        var query = db.PurchaseOrderLines.AsNoTracking().Include(x => x.PurchaseOrder)
            .Where(x => x.PurchaseOrder != null
                && (x.PurchaseOrder.Status == "Ordered" || x.PurchaseOrder.Status == "PartiallyReceived" || x.PurchaseOrder.Status == "Received")).AsQueryable();
        if (fromDate.HasValue) query = query.Where(x => x.PurchaseOrder != null && x.PurchaseOrder.OrderDate >= fromDate.Value.Date);
        if (toDate.HasValue) query = query.Where(x => x.PurchaseOrder != null && x.PurchaseOrder.OrderDate < toDate.Value.Date.AddDays(1));
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(x => x.ItemCodeSnapshot.Contains(term) || x.ItemNameSnapshot.Contains(term));
        }
        var lines = query.ToList();
        var ids = lines.Select(x => x.Id).ToList();
        var receipts = db.GoodsReceiptLines.AsNoTracking().Include(x => x.GoodsReceipt)
            .Where(x => ids.Contains(x.PurchaseOrderLineId) && x.GoodsReceipt != null && x.GoodsReceipt.Status == "Posted").ToList();
        return lines.GroupBy(x => new { x.ItemId, x.ItemCodeSnapshot, x.ItemNameSnapshot, x.UnitOfMeasureSnapshot })
            .Select(g =>
            {
                var itemLines = g.ToList();
                var itemReceipts = receipts.Where(x => itemLines.Any(l => l.Id == x.PurchaseOrderLineId)).ToList();
                var qty = itemLines.Sum(x => x.OrderedQuantity);
                return new ItemPurchaseHistoryRow(g.Key.ItemId, g.Key.ItemCodeSnapshot, g.Key.ItemNameSnapshot,
                    g.Key.UnitOfMeasureSnapshot, itemLines.Select(x => x.PurchaseOrderId).Distinct().Count(),
                    qty, itemReceipts.Sum(x => x.AcceptedQuantity), itemReceipts.Sum(x => x.RejectedQuantity),
                    Math.Max(0, qty - itemReceipts.Sum(x => x.AcceptedQuantity)),
                    qty == 0 ? 0 : itemLines.Sum(x => x.OrderedQuantity * x.UnitCost) / qty,
                    itemLines.OrderByDescending(x => x.PurchaseOrder?.OrderDate).First().UnitCost,
                    itemLines.Max(x => x.PurchaseOrder?.OrderDate));
            }).OrderBy(x => x.ItemCode).ToList();
    }

    public IReadOnlyList<OverduePurchaseOrderRow> GetOverduePurchaseOrders(DateTime asOfDate)
    {
        using var db = _contextFactory();
        var orders = db.PurchaseOrders.AsNoTracking().Include(x => x.Lines)
            .Where(x => x.ExpectedDate.HasValue && x.ExpectedDate.Value < asOfDate.Date
                && (x.Status == "Ordered" || x.Status == "PartiallyReceived")).ToList();
        var ids = orders.SelectMany(x => x.Lines).Select(x => x.Id).ToList();
        var accepted = db.GoodsReceiptLines.AsNoTracking().Include(x => x.GoodsReceipt)
            .Where(x => ids.Contains(x.PurchaseOrderLineId) && x.GoodsReceipt != null && x.GoodsReceipt.Status == "Posted")
            .GroupBy(x => x.PurchaseOrderLineId).ToDictionary(g => g.Key, g => g.Sum(y => y.AcceptedQuantity));
        return orders.Select(order =>
        {
            var pending = order.Lines.Select(line => new
            {
                Qty = Math.Max(0m, line.OrderedQuantity - accepted.GetValueOrDefault(line.Id)),
                Value = Math.Max(0m, line.OrderedQuantity - accepted.GetValueOrDefault(line.Id)) * line.UnitCost
            }).Where(x => x.Qty > 0).ToList();
            return new OverduePurchaseOrderRow(order.OrderNumber, order.OrderDate, order.ExpectedDate!.Value,
                order.SupplierCodeSnapshot, order.SupplierNameSnapshot, pending.Count, pending.Sum(x => x.Qty),
                pending.Sum(x => x.Value), (asOfDate.Date - order.ExpectedDate.Value.Date).Days);
        }).Where(x => x.PendingQuantity > 0).OrderByDescending(x => x.DaysOverdue).ToList();
    }

    public IReadOnlyList<MonthlyPurchaseSummary> GetMonthlySummary(int year)
    {
        using var db = _contextFactory();
        var orders = db.PurchaseOrders.AsNoTracking().Include(x => x.Lines)
            .Where(x => x.OrderDate.Year == year
                && (x.Status == "Ordered" || x.Status == "PartiallyReceived" || x.Status == "Received")).ToList();
        var receipts = db.GoodsReceiptLines.AsNoTracking().Include(x => x.GoodsReceipt)
            .Where(x => x.GoodsReceipt != null && x.GoodsReceipt.Status == "Posted"
                && x.GoodsReceipt.ReceiptDate.Year == year).ToList();
        return Enumerable.Range(1, 12).Select(month =>
        {
            var monthOrders = orders.Where(x => x.OrderDate.Month == month).ToList();
            var monthReceipts = receipts.Where(x => x.GoodsReceipt!.ReceiptDate.Month == month).ToList();
            return new MonthlyPurchaseSummary(year, month, monthOrders.Count,
                monthOrders.SelectMany(x => x.Lines).Sum(x => x.OrderedQuantity * x.UnitCost),
                monthReceipts.Sum(x => x.AcceptedQuantity), monthReceipts.Sum(x => x.RejectedQuantity));
        }).ToList();
    }
}
