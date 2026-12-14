using Microsoft.EntityFrameworkCore;
using UnitFlow360.Core.Entities;
using UnitFlow360.Infrastructure.Data;

namespace UnitFlow360.Infrastructure.Services;

public sealed record ProductionItemOption(int Id, string Code, string Name, string Unit)
{
    public string DisplayName => $"{Code} - {Name}";
}
public sealed record BomComponentInput(int ComponentItemId, decimal QuantityPer, decimal ScrapPercent, string? Notes = null);
public sealed record BillOfMaterialListRow(int Id, int FinishedItemId, string FinishedItemCode,
    string FinishedItemName, string RevisionCode, string Status, DateTime EffectiveFrom,
    DateTime? EffectiveTo, int ComponentCount)
{
    public string DisplayName => $"{FinishedItemCode} - {FinishedItemName} / Rev {RevisionCode} [{Status}]";
}
public sealed record MaterialRequirementRow(int ComponentItemId, string ItemCode, string ItemName,
    string Unit, decimal QuantityPer, decimal ScrapPercent, decimal RequiredQuantity,
    decimal OnHand, decimal Reserved, decimal Available, decimal Shortage);
public sealed record ProductionOrderListRow(string OrderNumber, DateTime PlannedStartDate,
    DateTime? RequiredByDate, string FinishedItemCode, string FinishedItemName,
    string BomRevision, decimal PlannedQuantity, string Status);
public sealed record ProductionPlanSummary(decimal PlannedQuantity, decimal TotalComponentLines,
    decimal TotalRequiredQuantity, decimal TotalShortageQuantity, int ShortageItems);

/// <summary>
/// Production planning foundation. BOMs and planned orders are persisted, while material checks are read-only.
/// This service deliberately does not issue raw material or receive finished-goods stock.
/// </summary>
public sealed class ProductionPlanningService
{
    public static decimal CalculateRequiredQuantity(decimal plannedQuantity, decimal quantityPer, decimal scrapPercent)
    {
        if (plannedQuantity <= 0 || quantityPer <= 0 || scrapPercent < 0 || scrapPercent > 100)
            throw new ArgumentOutOfRangeException(nameof(plannedQuantity),
                "Planned quantity and component quantity must be positive; scrap must be between 0 and 100 percent.");
        return decimal.Round(plannedQuantity * quantityPer * (1m + scrapPercent / 100m), 3,
            MidpointRounding.AwayFromZero);
    }

    public IReadOnlyList<ProductionItemOption> GetActiveItems()
    {
        using var db = DatabaseBootstrapper.CreateDbContext();
        return db.Items.AsNoTracking().Where(x => x.IsActive).OrderBy(x => x.Code)
            .Select(x => new ProductionItemOption(x.Id, x.Code, x.Name, x.UnitOfMeasure)).ToList();
    }

    public IReadOnlyList<BillOfMaterialListRow> GetBillOfMaterials(string? search = null)
    {
        using var db = DatabaseBootstrapper.CreateDbContext();
        var query = db.BillOfMaterials.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(x => x.FinishedItemCodeSnapshot.Contains(term)
                || x.FinishedItemNameSnapshot.Contains(term) || x.RevisionCode.Contains(term));
        }
        return query.OrderBy(x => x.FinishedItemCodeSnapshot).ThenByDescending(x => x.EffectiveFrom)
            .Select(x => new BillOfMaterialListRow(x.Id, x.FinishedItemId, x.FinishedItemCodeSnapshot,
                x.FinishedItemNameSnapshot, x.RevisionCode, x.Status, x.EffectiveFrom, x.EffectiveTo, x.Lines.Count))
            .ToList();
    }

    public int CreateBillOfMaterial(int finishedItemId, string revisionCode, DateTime effectiveFrom,
        IEnumerable<BomComponentInput> components, string? notes = null)
    {
        ArgumentNullException.ThrowIfNull(components);
        var requested = components.ToList();
        revisionCode = (revisionCode ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(revisionCode) || revisionCode.Length > 20)
            throw new InvalidOperationException("Enter a BOM revision up to 20 characters.");
        if (requested.Count == 0) throw new InvalidOperationException("Add at least one component to the BOM.");
        if (requested.Any(x => x.ComponentItemId <= 0 || x.QuantityPer <= 0
            || decimal.Round(x.QuantityPer, 3) != x.QuantityPer
            || x.ScrapPercent < 0 || x.ScrapPercent > 100
            || decimal.Round(x.ScrapPercent, 2) != x.ScrapPercent))
            throw new InvalidOperationException("Component quantities must be positive (up to 3 decimals) and scrap must be 0–100% (up to 2 decimals).");
        if (requested.GroupBy(x => x.ComponentItemId).Any(g => g.Count() > 1))
            throw new InvalidOperationException("Each component item can appear only once in a BOM.");

        using var db = DatabaseBootstrapper.CreateDbContext();
        var finished = db.Items.SingleOrDefault(x => x.Id == finishedItemId && x.IsActive)
            ?? throw new InvalidOperationException("Select an active finished item.");
        if (requested.Any(x => x.ComponentItemId == finishedItemId))
            throw new InvalidOperationException("A finished item cannot be its own component.");
        var componentIds = requested.Select(x => x.ComponentItemId).ToList();
        var items = db.Items.Where(x => componentIds.Contains(x.Id) && x.IsActive).ToDictionary(x => x.Id);
        if (items.Count != componentIds.Count)
            throw new InvalidOperationException("One or more selected component items are missing or inactive.");
        if (db.BillOfMaterials.Any(x => x.FinishedItemId == finishedItemId && x.RevisionCode == revisionCode))
            throw new InvalidOperationException("This revision code already exists for the selected finished item.");

        var bom = new BillOfMaterial
        {
            FinishedItemId = finished.Id,
            FinishedItemCodeSnapshot = finished.Code,
            FinishedItemNameSnapshot = finished.Name,
            RevisionCode = revisionCode,
            Status = "Draft",
            EffectiveFrom = effectiveFrom.Date,
            Notes = Clean(notes)
        };
        foreach (var input in requested)
        {
            var item = items[input.ComponentItemId];
            bom.Lines.Add(new BillOfMaterialLine
            {
                ComponentItemId = item.Id,
                ComponentItemCodeSnapshot = item.Code,
                ComponentItemNameSnapshot = item.Name,
                UnitOfMeasureSnapshot = item.UnitOfMeasure,
                QuantityPer = input.QuantityPer,
                ScrapPercent = input.ScrapPercent,
                Notes = Clean(input.Notes)
            });
        }
        db.BillOfMaterials.Add(bom);
        db.SaveChanges();
        return bom.Id;
    }

    public void ActivateBillOfMaterial(int billOfMaterialId)
    {
        using var db = DatabaseBootstrapper.CreateDbContext();
        var bom = db.BillOfMaterials.Include(x => x.Lines)
            .SingleOrDefault(x => x.Id == billOfMaterialId)
            ?? throw new InvalidOperationException("Bill of Materials was not found.");
        if (bom.Status != "Draft") throw new InvalidOperationException("Only a draft BOM can be activated.");
        if (bom.Lines.Count == 0) throw new InvalidOperationException("A BOM must contain at least one component.");
        var active = db.BillOfMaterials.Where(x => x.FinishedItemId == bom.FinishedItemId && x.Status == "Active").ToList();
        if (active.Any(x => x.EffectiveFrom >= bom.EffectiveFrom))
            throw new InvalidOperationException("The new BOM effective date must be later than the current active revision.");
        foreach (var previous in active)
        {
            previous.Status = "Superseded";
            previous.EffectiveTo = bom.EffectiveFrom.AddDays(-1);
        }
        bom.Status = "Active";
        db.SaveChanges();
    }

    public IReadOnlyList<MaterialRequirementRow> CalculateMaterialRequirements(int billOfMaterialId, decimal plannedQuantity)
    {
        if (plannedQuantity <= 0 || decimal.Round(plannedQuantity, 3) != plannedQuantity)
            throw new InvalidOperationException("Enter a positive planned quantity with up to 3 decimal places.");
        using var db = DatabaseBootstrapper.CreateDbContext();
        var bom = db.BillOfMaterials.AsNoTracking().Include(x => x.Lines)
            .SingleOrDefault(x => x.Id == billOfMaterialId)
            ?? throw new InvalidOperationException("Bill of Materials was not found.");
        var ids = bom.Lines.Select(x => x.ComponentItemId).Distinct().ToList();
        var movementLines = db.StockMovementLines.AsNoTracking().Where(x => ids.Contains(x.ItemId))
            .Select(x => new { x.ItemId, x.Quantity, Type = x.StockMovement!.MovementType }).ToList();
        var salesLines = db.SalesOrderLines.AsNoTracking()
            .Where(x => ids.Contains(x.ItemId)
                && (x.SalesOrder!.Status == "Confirmed" || x.SalesOrder.Status == "PartiallyDispatched"))
            .Select(x => new { x.Id, x.ItemId, x.Quantity }).ToList();
        var salesIds = salesLines.Select(x => x.Id).ToList();
        var dispatched = db.DispatchLines.AsNoTracking().Where(x => salesIds.Contains(x.SalesOrderLineId))
            .GroupBy(x => x.SalesOrderLineId).Select(g => new { Id = g.Key, Qty = g.Sum(y => y.Quantity) })
            .ToDictionary(x => x.Id, x => x.Qty);
        var reserved = salesLines.GroupBy(x => x.ItemId)
            .ToDictionary(g => g.Key, g => g.Sum(x => x.Quantity - dispatched.GetValueOrDefault(x.Id)));

        return bom.Lines.OrderBy(x => x.ComponentItemCodeSnapshot).Select(line =>
        {
            var onHand = movementLines.Where(x => x.ItemId == line.ComponentItemId).Sum(x =>
                x.Type is "Opening" or "Receipt" or "Adjustment" or "QuarantineRelease" ? x.Quantity
                : x.Type is "Issue" or "AdjustmentOut" ? -x.Quantity
                : x.Type == "StocktakeDelta" ? x.Quantity : 0m);
            var held = reserved.GetValueOrDefault(line.ComponentItemId);
            var available = onHand - held;
            var required = CalculateRequiredQuantity(plannedQuantity, line.QuantityPer, line.ScrapPercent);
            return new MaterialRequirementRow(line.ComponentItemId, line.ComponentItemCodeSnapshot,
                line.ComponentItemNameSnapshot, line.UnitOfMeasureSnapshot, line.QuantityPer,
                line.ScrapPercent, required, onHand, held, available, Math.Max(0m, required - available));
        }).ToList();
    }

    public string CreateProductionOrder(int billOfMaterialId, decimal plannedQuantity,
        DateTime plannedStartDate, DateTime? requiredByDate, string? notes = null)
    {
        if (plannedQuantity <= 0 || decimal.Round(plannedQuantity, 3) != plannedQuantity)
            throw new InvalidOperationException("Planned production quantity must be positive with up to 3 decimal places.");
        if (requiredByDate.HasValue && requiredByDate.Value.Date < plannedStartDate.Date)
            throw new InvalidOperationException("Required-by date cannot be earlier than the planned start date.");
        using var db = DatabaseBootstrapper.CreateDbContext();
        var bom = db.BillOfMaterials.Include(x => x.Lines)
            .SingleOrDefault(x => x.Id == billOfMaterialId && x.Status == "Active")
            ?? throw new InvalidOperationException("Select an active BOM revision before creating a production plan.");
        if (bom.EffectiveFrom.Date > plannedStartDate.Date
            || (bom.EffectiveTo.HasValue && bom.EffectiveTo.Value.Date < plannedStartDate.Date))
            throw new InvalidOperationException("The selected BOM revision is not effective on the planned start date.");
        if (bom.Lines.Count == 0) throw new InvalidOperationException("The selected BOM has no components.");
        var prefix = $"MO-{plannedStartDate:yyyy}-";
        var last = db.ProductionOrders.Where(x => x.OrderNumber.StartsWith(prefix))
            .Select(x => x.OrderNumber).OrderByDescending(x => x).FirstOrDefault();
        var next = 1;
        if (last is not null && int.TryParse(last[prefix.Length..], out var parsed)) next = parsed + 1;
        var number = prefix + next.ToString("D6");
        db.ProductionOrders.Add(new ProductionOrder
        {
            OrderNumber = number,
            FinishedItemId = bom.FinishedItemId,
            BillOfMaterialId = bom.Id,
            FinishedItemCodeSnapshot = bom.FinishedItemCodeSnapshot,
            FinishedItemNameSnapshot = bom.FinishedItemNameSnapshot,
            BomRevisionSnapshot = bom.RevisionCode,
            PlannedQuantity = plannedQuantity,
            PlannedStartDate = plannedStartDate.Date,
            RequiredByDate = requiredByDate?.Date,
            Status = "Planned",
            Notes = Clean(notes)
        });
        db.SaveChanges();
        return number;
    }

    public IReadOnlyList<ProductionOrderListRow> GetProductionOrders()
    {
        using var db = DatabaseBootstrapper.CreateDbContext();
        return db.ProductionOrders.AsNoTracking().OrderByDescending(x => x.PlannedStartDate)
            .ThenByDescending(x => x.Id)
            .Select(x => new ProductionOrderListRow(x.OrderNumber, x.PlannedStartDate, x.RequiredByDate,
                x.FinishedItemCodeSnapshot, x.FinishedItemNameSnapshot, x.BomRevisionSnapshot,
                x.PlannedQuantity, x.Status)).ToList();
    }

    public void CancelProductionOrder(string orderNumber)
    {
        using var db = DatabaseBootstrapper.CreateDbContext();
        var order = db.ProductionOrders.SingleOrDefault(x => x.OrderNumber == orderNumber)
            ?? throw new InvalidOperationException("Production order was not found.");
        if (order.Status != "Planned")
            throw new InvalidOperationException("Only a planned production order can be cancelled in this planning phase.");
        order.Status = "Cancelled";
        order.UpdatedAtUtc = DateTime.UtcNow;
        db.SaveChanges();
    }

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
