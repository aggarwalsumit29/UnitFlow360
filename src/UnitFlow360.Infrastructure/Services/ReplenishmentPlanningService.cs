using Microsoft.EntityFrameworkCore;
using UnitFlow360.Infrastructure.Data;

namespace UnitFlow360.Infrastructure.Services;

public sealed record ReplenishmentPlanningRow(
    string ItemCode, string ItemName, string Category, string Unit,
    decimal OnHand, decimal Reserved, decimal Available,
    decimal ReorderLevel, decimal TargetStockLevel,
    decimal OpenPurchaseOrderQuantity, decimal ProjectedAvailable,
    decimal SuggestedOrderQuantity, string Recommendation);

public sealed record ReplenishmentPlanningSummary(
    int ActiveItemCount, int ReorderItems, int ItemsWithOpenPurchaseOrders,
    decimal TotalSuggestedQuantity, decimal TotalOpenPurchaseOrderQuantity);

/// <summary>
/// Read-only replenishment recommendations. Suggestions are quantity-based and do not create purchase orders.
/// </summary>
public sealed class ReplenishmentPlanningService
{
    public static decimal CalculateSuggestedQuantity(decimal available, decimal openPurchaseOrderQuantity,
        decimal reorderLevel, decimal targetStockLevel)
    {
        if (openPurchaseOrderQuantity < 0 || reorderLevel < 0 || targetStockLevel < 0)
            throw new ArgumentOutOfRangeException(nameof(openPurchaseOrderQuantity),
                "Stock thresholds and open purchase quantities cannot be negative.");
        if (reorderLevel <= 0 || available > reorderLevel) return 0m;
        var target = Math.Max(targetStockLevel, reorderLevel);
        return Math.Max(0m, target - available - openPurchaseOrderQuantity);
    }

    public (ReplenishmentPlanningSummary Summary, IReadOnlyList<ReplenishmentPlanningRow> Rows) GetReport()
    {
        using var db = DatabaseBootstrapper.CreateDbContext();
        var items = db.Items.AsNoTracking().Include(x => x.Category)
            .Where(x => x.IsActive).OrderBy(x => x.Code).ToList();
        var ids = items.Select(x => x.Id).ToList();

        var movementLines = db.StockMovementLines.AsNoTracking().Where(x => ids.Contains(x.ItemId))
            .Select(x => new { x.ItemId, x.Quantity, Type = x.StockMovement!.MovementType }).ToList();
        var salesLines = db.SalesOrderLines.AsNoTracking()
            .Where(x => ids.Contains(x.ItemId)
                && (x.SalesOrder!.Status == "Confirmed" || x.SalesOrder.Status == "PartiallyDispatched"))
            .Select(x => new { x.Id, x.ItemId, x.Quantity }).ToList();
        var salesLineIds = salesLines.Select(x => x.Id).ToList();
        var dispatched = db.DispatchLines.AsNoTracking().Where(x => salesLineIds.Contains(x.SalesOrderLineId))
            .GroupBy(x => x.SalesOrderLineId).Select(g => new { Id = g.Key, Quantity = g.Sum(y => y.Quantity) })
            .ToDictionary(x => x.Id, x => x.Quantity);
        var reservations = salesLines.GroupBy(x => x.ItemId)
            .ToDictionary(g => g.Key, g => g.Sum(x => x.Quantity - dispatched.GetValueOrDefault(x.Id)));

        var openPoLines = db.PurchaseOrderLines.AsNoTracking()
            .Where(x => ids.Contains(x.ItemId)
                && (x.PurchaseOrder!.Status == "Ordered" || x.PurchaseOrder.Status == "PartiallyReceived"))
            .Select(x => new { x.Id, x.ItemId, x.OrderedQuantity }).ToList();
        var poLineIds = openPoLines.Select(x => x.Id).ToList();
        var accepted = db.GoodsReceiptLines.AsNoTracking()
            .Where(x => poLineIds.Contains(x.PurchaseOrderLineId))
            .GroupBy(x => x.PurchaseOrderLineId)
            .Select(g => new { Id = g.Key, Quantity = g.Sum(y => y.AcceptedQuantity) })
            .ToDictionary(x => x.Id, x => x.Quantity);
        var openByItem = openPoLines.GroupBy(x => x.ItemId)
            .ToDictionary(g => g.Key, g => g.Sum(x => Math.Max(0m, x.OrderedQuantity - accepted.GetValueOrDefault(x.Id))));

        var rows = items.Select(item =>
        {
            var onHand = movementLines.Where(x => x.ItemId == item.Id).Sum(x =>
                x.Type is "Opening" or "Receipt" or "Adjustment" or "QuarantineRelease" ? x.Quantity
                : x.Type is "Issue" or "AdjustmentOut" ? -x.Quantity
                : x.Type == "StocktakeDelta" ? x.Quantity : 0m);
            var reserved = reservations.GetValueOrDefault(item.Id);
            var available = onHand - reserved;
            var openPo = openByItem.GetValueOrDefault(item.Id);
            var projected = available + openPo;
            var suggested = CalculateSuggestedQuantity(available, openPo, item.ReorderLevel, item.TargetStockLevel);
            var recommendation = item.ReorderLevel <= 0 ? "Set reorder level"
                : suggested > 0 ? "Purchase suggested"
                : available <= item.ReorderLevel && openPo > 0 ? "Covered by open PO"
                : available <= item.ReorderLevel ? "Review target stock"
                : "No action";
            return new ReplenishmentPlanningRow(item.Code, item.Name, item.Category?.Name ?? "",
                item.UnitOfMeasure, onHand, reserved, available, item.ReorderLevel,
                item.TargetStockLevel, openPo, projected, suggested, recommendation);
        }).ToList();

        var summary = new ReplenishmentPlanningSummary(rows.Count,
            rows.Count(x => x.SuggestedOrderQuantity > 0),
            rows.Count(x => x.OpenPurchaseOrderQuantity > 0),
            rows.Sum(x => x.SuggestedOrderQuantity),
            rows.Sum(x => x.OpenPurchaseOrderQuantity));
        return (summary, rows);
    }
}
