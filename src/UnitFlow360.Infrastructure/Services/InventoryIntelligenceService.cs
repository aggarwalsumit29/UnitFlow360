using Microsoft.EntityFrameworkCore;
using UnitFlow360.Infrastructure.Data;

namespace UnitFlow360.Infrastructure.Services;

public sealed record InventoryIntelligenceRow(
    string ItemCode, string ItemName, string Category, string Unit,
    decimal OnHand, decimal Reserved, decimal Available,
    DateTime? LastInboundDate, int? StockAgeDays,
    DateTime? LastMovementDate, int? DaysSinceMovement,
    decimal? LastRecordedPurchaseCost, decimal? EstimatedStockValue,
    string MovementStatus);

public sealed record InventoryIntelligenceSummary(
    int ItemCount, decimal TotalOnHand, decimal TotalReserved, decimal TotalAvailable,
    decimal EstimatedValue, int ItemsWithoutCost, int SlowMovingItems, int NonMovingItems);

/// <summary>
/// Read-only stock activity and indicative valuation based on the latest recorded PO unit cost.
/// This is not FIFO/weighted-average accounting valuation.
/// </summary>
public sealed class InventoryIntelligenceService
{
    public static string ClassifyMovementAge(int? daysSinceMovement, int slowMovingDays = 30, int nonMovingDays = 90)
    {
        if (slowMovingDays < 1 || nonMovingDays <= slowMovingDays)
            throw new ArgumentOutOfRangeException(nameof(nonMovingDays),
                "Non-moving threshold must be greater than the positive slow-moving threshold.");
        if (!daysSinceMovement.HasValue || daysSinceMovement.Value >= nonMovingDays) return "Non-moving";
        if (daysSinceMovement.Value >= slowMovingDays) return "Slow-moving";
        return "Moving";
    }

    public (InventoryIntelligenceSummary Summary, IReadOnlyList<InventoryIntelligenceRow> Rows)
        GetReport(int slowMovingDays = 30, int nonMovingDays = 90)
    {
        if (slowMovingDays < 1 || nonMovingDays <= slowMovingDays)
            throw new ArgumentOutOfRangeException(nameof(nonMovingDays),
                "Non-moving threshold must be greater than the positive slow-moving threshold.");

        using var db = DatabaseBootstrapper.CreateDbContext();
        var today = DateTime.Today;
        var items = db.Items.AsNoTracking().Include(x => x.Category)
            .Where(x => x.IsActive).OrderBy(x => x.Code).ToList();
        var ids = items.Select(x => x.Id).ToList();

        var movementLines = db.StockMovementLines.AsNoTracking()
            .Where(x => ids.Contains(x.ItemId))
            .Select(x => new { x.ItemId, x.Quantity, x.StockMovement!.MovementDate,
                x.StockMovement.MovementType }).ToList();

        var orderLines = db.SalesOrderLines.AsNoTracking()
            .Where(x => ids.Contains(x.ItemId)
                && (x.SalesOrder!.Status == "Confirmed" || x.SalesOrder.Status == "PartiallyDispatched"))
            .Select(x => new { x.Id, x.ItemId, x.Quantity }).ToList();
        var orderLineIds = orderLines.Select(x => x.Id).ToList();
        var dispatched = db.DispatchLines.AsNoTracking().Where(x => orderLineIds.Contains(x.SalesOrderLineId))
            .GroupBy(x => x.SalesOrderLineId)
            .Select(g => new { Id = g.Key, Quantity = g.Sum(y => y.Quantity) })
            .ToDictionary(x => x.Id, x => x.Quantity);
        var reservations = orderLines.GroupBy(x => x.ItemId)
            .ToDictionary(g => g.Key, g => g.Sum(x => x.Quantity - dispatched.GetValueOrDefault(x.Id)));

        var latestCosts = db.PurchaseOrderLines.AsNoTracking()
            .Where(x => ids.Contains(x.ItemId) && x.UnitCost > 0)
            .Select(x => new { x.ItemId, x.UnitCost, x.PurchaseOrder!.OrderDate, x.PurchaseOrder.Id })
            .ToList()
            .GroupBy(x => x.ItemId)
            .ToDictionary(g => g.Key, g => g.OrderByDescending(x => x.OrderDate)
                .ThenByDescending(x => x.Id).First().UnitCost);

        var rows = items.Select(item =>
        {
            var lines = movementLines.Where(x => x.ItemId == item.Id).ToList();
            var onHand = lines.Sum(x => x.MovementType is "Opening" or "Receipt" or "Adjustment" or "QuarantineRelease" or "QuarantineRelease"
                ? x.Quantity : x.MovementType is "Issue" or "AdjustmentOut" ? -x.Quantity
                : x.MovementType == "StocktakeDelta" ? x.Quantity : 0m);
            var reserved = reservations.GetValueOrDefault(item.Id);
            var lastInbound = lines.Where(x => x.MovementType is "Opening" or "Receipt" or "Adjustment" or "QuarantineRelease" or "QuarantineRelease" && x.Quantity > 0)
                .Select(x => (DateTime?)x.MovementDate.Date).Max();
            var lastMovement = lines.Select(x => (DateTime?)x.MovementDate.Date).Max();
            var stockAge = onHand > 0 && lastInbound.HasValue
                ? Math.Max(0, (today - lastInbound.Value).Days) : (int?)null;
            var daysSince = lastMovement.HasValue ? Math.Max(0, (today - lastMovement.Value).Days) : (int?)null;
            var cost = latestCosts.GetValueOrDefault(item.Id);
            var estimatedValue = cost > 0 ? onHand * cost : (decimal?)null;
            var status = onHand <= 0 ? "No on-hand stock"
                : ClassifyMovementAge(daysSince, slowMovingDays, nonMovingDays);
            return new InventoryIntelligenceRow(item.Code, item.Name, item.Category?.Name ?? "",
                item.UnitOfMeasure, onHand, reserved, onHand - reserved, lastInbound, stockAge,
                lastMovement, daysSince, cost > 0 ? cost : null, estimatedValue, status);
        }).ToList();

        var summary = new InventoryIntelligenceSummary(rows.Count, rows.Sum(x => x.OnHand),
            rows.Sum(x => x.Reserved), rows.Sum(x => x.Available),
            rows.Sum(x => x.EstimatedStockValue ?? 0m), rows.Count(x => !x.LastRecordedPurchaseCost.HasValue),
            rows.Count(x => x.MovementStatus == "Slow-moving"),
            rows.Count(x => x.MovementStatus == "Non-moving"));
        return (summary, rows);
    }
}
