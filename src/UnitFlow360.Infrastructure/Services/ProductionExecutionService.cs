using Microsoft.EntityFrameworkCore;
using UnitFlow360.Core.Entities;
using UnitFlow360.Infrastructure.Data;

namespace UnitFlow360.Infrastructure.Services;

public sealed record ProductionExecutionOrderRow(string OrderNumber, string FinishedItemCode,
    string FinishedItemName, string BomRevision, decimal PlannedQuantity, decimal ProducedQuantity,
    decimal RemainingQuantity, string Status, DateTime PlannedStartDate, DateTime? RequiredByDate);
public sealed record ProductionIssueComponentRow(int ItemId, string ItemCode, string ItemName,
    string Unit, decimal RequiredForPlan, decimal Issued, decimal RemainingToIssue, decimal OnHand,
    decimal SalesReserved, decimal Available);
public sealed record ProductionExecutionDocumentRow(string DocumentNumber, string DocumentType,
    DateTime DocumentDate, string OrderNumber, string FinishedItemName, decimal TotalQuantity, string Notes);
public sealed record ProductionIssueInput(int ItemId, decimal Quantity);
public sealed record ProductionMaterialReturnInput(int ItemId, decimal Quantity);

/// <summary>
/// Posts production material issues and finished-goods receipts atomically with their stock movements.
/// Production issues and receipts remain linked to their originating production order.
/// </summary>
public sealed class ProductionExecutionService
{
    private readonly Func<UnitFlow360DbContext> _factory;

    public ProductionExecutionService() : this(DatabaseBootstrapper.CreateDbContext) { }

    public ProductionExecutionService(Func<UnitFlow360DbContext> factory)
        => _factory = factory ?? throw new ArgumentNullException(nameof(factory));

    public static decimal CalculateMaximumProducibleQuantity(decimal plannedQuantity,
        IEnumerable<(decimal IssuedQuantity, decimal QuantityPer, decimal ScrapPercent)> components)
    {
        if (plannedQuantity <= 0) throw new ArgumentOutOfRangeException(nameof(plannedQuantity));
        ArgumentNullException.ThrowIfNull(components);
        var rows = components.ToList();
        if (rows.Count == 0) throw new ArgumentException("At least one BOM component is required.", nameof(components));
        if (rows.Any(x => x.IssuedQuantity < 0 || x.QuantityPer <= 0 || x.ScrapPercent < 0 || x.ScrapPercent > 100))
            throw new ArgumentOutOfRangeException(nameof(components));
        var supported = rows.Select(x =>
        {
            var perUnit = x.QuantityPer * (1m + x.ScrapPercent / 100m);
            return decimal.Floor(x.IssuedQuantity / perUnit * 1000m) / 1000m;
        });
        return Math.Min(plannedQuantity, supported.Min());
    }

    public IReadOnlyList<ProductionExecutionOrderRow> GetOrders()
    {
        using var db = _factory();
        var orders = db.ProductionOrders.AsNoTracking().OrderByDescending(x => x.PlannedStartDate)
            .ThenByDescending(x => x.Id).ToList();
        var ids = orders.Select(x => x.Id).ToList();
        var produced = db.ProductionExecutionDocuments.AsNoTracking()
            .Where(x => ids.Contains(x.ProductionOrderId) && x.DocumentType == "Finished Receipt")
            .SelectMany(x => x.Lines.Select(line => new { x.ProductionOrderId, line.Quantity }))
            .ToList().GroupBy(x => x.ProductionOrderId)
            .ToDictionary(g => g.Key, g => g.Sum(x => x.Quantity));
        return orders.Select(x =>
        {
            var quantity = produced.GetValueOrDefault(x.Id);
            return new ProductionExecutionOrderRow(x.OrderNumber, x.FinishedItemCodeSnapshot,
                x.FinishedItemNameSnapshot, x.BomRevisionSnapshot, x.PlannedQuantity, quantity,
                Math.Max(0m, x.PlannedQuantity - quantity), x.Status, x.PlannedStartDate, x.RequiredByDate);
        }).ToList();
    }

    public void ReleaseOrder(string orderNumber)
    {
        using var db = _factory();
        using var tx = db.Database.BeginTransaction();
        var order = db.ProductionOrders.SingleOrDefault(x => x.OrderNumber == orderNumber)
            ?? throw new InvalidOperationException("Production order was not found.");
        if (order.Status != "Planned")
            throw new InvalidOperationException("Only a planned production order can be released.");
        var bom = db.BillOfMaterials.Include(x => x.Lines)
            .SingleOrDefault(x => x.Id == order.BillOfMaterialId)
            ?? throw new InvalidOperationException("The production order's BOM revision was not found.");
        if (bom.Lines.Count == 0) throw new InvalidOperationException("The BOM has no components.");
        order.Status = "Released";
        order.UpdatedAtUtc = DateTime.UtcNow;
        db.SaveChanges();
        tx.Commit();
    }

    public IReadOnlyList<ProductionIssueComponentRow> GetIssueComponents(string orderNumber)
    {
        using var db = _factory();
        var order = db.ProductionOrders.SingleOrDefault(x => x.OrderNumber == orderNumber)
            ?? throw new InvalidOperationException("Production order was not found.");
        var bom = db.BillOfMaterials.AsNoTracking().Include(x => x.Lines)
            .Single(x => x.Id == order.BillOfMaterialId);
        return BuildIssueRows(db, order, bom);
    }

    public string IssueMaterials(string orderNumber, IEnumerable<ProductionIssueInput> inputs,
        DateTime issueDate, string? notes = null)
    {
        ArgumentNullException.ThrowIfNull(inputs);
        var requested = inputs.ToList();
        if (requested.Count == 0) throw new InvalidOperationException("Add at least one component issue line.");
        if (requested.Any(x => x.ItemId <= 0 || x.Quantity <= 0 || decimal.Round(x.Quantity, 3) != x.Quantity))
            throw new InvalidOperationException("Issue quantities must be positive and have up to 3 decimal places.");
        if (requested.GroupBy(x => x.ItemId).Any(g => g.Count() > 1))
            throw new InvalidOperationException("A component can appear only once in an issue document.");

        using var db = _factory();
        using var tx = db.Database.BeginTransaction();
        var order = db.ProductionOrders.SingleOrDefault(x => x.OrderNumber == orderNumber)
            ?? throw new InvalidOperationException("Production order was not found.");
        if (order.Status is not ("Released" or "InProgress"))
            throw new InvalidOperationException("Release the production order before issuing components.");
        var bom = db.BillOfMaterials.Include(x => x.Lines).Single(x => x.Id == order.BillOfMaterialId);
        var allowed = bom.Lines.ToDictionary(x => x.ComponentItemId);
        if (requested.Any(x => !allowed.ContainsKey(x.ItemId)))
            throw new InvalidOperationException("One or more issue lines are not components of this production order.");

        var alreadyIssued = GetIssuedQuantities(db, order.Id);
        var itemIds = requested.Select(x => x.ItemId).ToList();
        var items = db.Items.Where(x => itemIds.Contains(x.Id) && x.IsActive).ToDictionary(x => x.Id);
        if (items.Count != itemIds.Count)
            throw new InvalidOperationException("An issue line refers to an inactive or missing item.");

        var movementLines = db.StockMovementLines.AsNoTracking().Where(x => itemIds.Contains(x.ItemId))
            .Select(x => new { x.ItemId, x.Quantity, Type = x.StockMovement!.MovementType }).ToList();
        var balances = movementLines.GroupBy(x => x.ItemId).ToDictionary(g => g.Key, g =>
            g.Sum(x => x.Type is "Opening" or "Receipt" or "Adjustment" or "QuarantineRelease" ? x.Quantity
                : x.Type is "Issue" or "AdjustmentOut" ? -x.Quantity
                : x.Type == "StocktakeDelta" ? x.Quantity : 0m));
        var salesLines = db.SalesOrderLines.AsNoTracking()
            .Where(x => itemIds.Contains(x.ItemId)
                && (x.SalesOrder!.Status == "Confirmed" || x.SalesOrder.Status == "PartiallyDispatched"))
            .Select(x => new { x.Id, x.ItemId, x.Quantity }).ToList();
        var salesLineIds = salesLines.Select(x => x.Id).ToList();
        var dispatched = db.DispatchLines.AsNoTracking().Where(x => salesLineIds.Contains(x.SalesOrderLineId))
            .GroupBy(x => x.SalesOrderLineId).Select(g => new { Id = g.Key, Qty = g.Sum(y => y.Quantity) })
            .ToDictionary(x => x.Id, x => x.Qty);
        var reservations = salesLines.GroupBy(x => x.ItemId)
            .ToDictionary(g => g.Key, g => g.Sum(x => x.Quantity - dispatched.GetValueOrDefault(x.Id)));

        foreach (var input in requested)
        {
            var bomLine = allowed[input.ItemId];
            var max = ProductionPlanningService.CalculateRequiredQuantity(order.PlannedQuantity,
                bomLine.QuantityPer, bomLine.ScrapPercent);
            var cumulative = alreadyIssued.GetValueOrDefault(input.ItemId) + input.Quantity;
            if (cumulative > max)
                throw new InvalidOperationException($"Issue quantity for {items[input.ItemId].Code} exceeds the BOM requirement. Remaining to issue: {Math.Max(0m, max - alreadyIssued.GetValueOrDefault(input.ItemId)):0.###}.");
            var available = balances.GetValueOrDefault(input.ItemId) - reservations.GetValueOrDefault(input.ItemId);
            if (input.Quantity > available)
                throw new InvalidOperationException($"Insufficient available stock for {items[input.ItemId].Code}. On hand: {balances.GetValueOrDefault(input.ItemId):0.###}; customer reserved: {reservations.GetValueOrDefault(input.ItemId):0.###}; available: {available:0.###}.");
        }

        var movement = CreateMovement(db, "Issue", issueDate, requested.Select(x => (x.ItemId, x.Quantity)),
            "Production Order " + orderNumber, notes ?? "Production material issue");
        var document = new ProductionExecutionDocument
        {
            DocumentNumber = NextExecutionNumber(db, "MI", issueDate),
            DocumentType = "Material Issue",
            ProductionOrderId = order.Id,
            StockMovementId = movement.Id,
            DocumentDate = issueDate.Date,
            Notes = Clean(notes)
        };
        foreach (var input in requested)
        {
            var item = items[input.ItemId];
            document.Lines.Add(new ProductionExecutionLine
            {
                ItemId = item.Id, ItemCodeSnapshot = item.Code, ItemNameSnapshot = item.Name,
                UnitOfMeasureSnapshot = item.UnitOfMeasure, Quantity = input.Quantity
            });
        }
        db.ProductionExecutionDocuments.Add(document);
        order.Status = "InProgress";
        order.UpdatedAtUtc = DateTime.UtcNow;
        db.SaveChanges();
        tx.Commit();
        return document.DocumentNumber;
    }

    public string ReceiveFinishedGoods(string orderNumber, decimal quantity, DateTime receiptDate, string? notes = null)
    {
        if (quantity <= 0 || decimal.Round(quantity, 3) != quantity)
            throw new InvalidOperationException("Finished quantity must be positive and have up to 3 decimal places.");
        using var db = _factory();
        using var tx = db.Database.BeginTransaction();
        var order = db.ProductionOrders.SingleOrDefault(x => x.OrderNumber == orderNumber)
            ?? throw new InvalidOperationException("Production order was not found.");
        if (order.Status is not ("Released" or "InProgress"))
            throw new InvalidOperationException("Only a released or in-progress production order can receive finished goods.");
        var bom = db.BillOfMaterials.Include(x => x.Lines).Single(x => x.Id == order.BillOfMaterialId);
        var produced = GetProducedQuantity(db, order.Id);
        if (produced + quantity > order.PlannedQuantity)
            throw new InvalidOperationException($"Receipt exceeds remaining production quantity. Remaining: {order.PlannedQuantity - produced:0.###}.");

        var issued = GetIssuedQuantities(db, order.Id);
        var producible = CalculateMaximumProducibleQuantity(order.PlannedQuantity,
            bom.Lines.Select(line => (issued.GetValueOrDefault(line.ComponentItemId),
                line.QuantityPer, line.ScrapPercent)));
        if (produced + quantity > producible)
            throw new InvalidOperationException($"Insufficient issued components to support this receipt. Issued materials currently support up to {producible:0.###} finished units; already received {produced:0.###}.");

        var item = db.Items.SingleOrDefault(x => x.Id == order.FinishedItemId && x.IsActive)
            ?? throw new InvalidOperationException("Finished item is inactive or missing.");
        var movement = CreateMovement(db, "Receipt", receiptDate,
            new[] { (item.Id, quantity) }, "Production Order " + orderNumber,
            notes ?? "Finished goods receipt from production");
        var document = new ProductionExecutionDocument
        {
            DocumentNumber = NextExecutionNumber(db, "FG", receiptDate),
            DocumentType = "Finished Receipt",
            ProductionOrderId = order.Id,
            StockMovementId = movement.Id,
            DocumentDate = receiptDate.Date,
            Notes = Clean(notes)
        };
        document.Lines.Add(new ProductionExecutionLine
        {
            ItemId = item.Id, ItemCodeSnapshot = item.Code, ItemNameSnapshot = item.Name,
            UnitOfMeasureSnapshot = item.UnitOfMeasure, Quantity = quantity
        });
        db.ProductionExecutionDocuments.Add(document);
        order.Status = "InProgress";
        order.UpdatedAtUtc = DateTime.UtcNow;
        db.SaveChanges();
        tx.Commit();
        return document.DocumentNumber;
    }

    public string ReturnUnusedMaterials(string orderNumber, IEnumerable<ProductionMaterialReturnInput> inputs,
        DateTime returnDate, string? notes = null)
    {
        ArgumentNullException.ThrowIfNull(inputs);
        var requested = inputs.ToList();
        if (requested.Count == 0) throw new InvalidOperationException("Add at least one material return line.");
        if (requested.Any(x => x.ItemId <= 0 || x.Quantity <= 0 || decimal.Round(x.Quantity, 3) != x.Quantity))
            throw new InvalidOperationException("Return quantities must be positive and have up to 3 decimal places.");
        if (requested.GroupBy(x => x.ItemId).Any(g => g.Count() > 1))
            throw new InvalidOperationException("A component can appear only once in a material return document.");

        using var db = _factory();
        using var tx = db.Database.BeginTransaction();
        var order = db.ProductionOrders.SingleOrDefault(x => x.OrderNumber == orderNumber)
            ?? throw new InvalidOperationException("Production order was not found.");
        if (order.Status is not ("Released" or "InProgress"))
            throw new InvalidOperationException("Material can only be returned against a released or in-progress production order.");

        var bom = db.BillOfMaterials.Include(x => x.Lines).Single(x => x.Id == order.BillOfMaterialId);
        var allowed = bom.Lines.ToDictionary(x => x.ComponentItemId);
        if (requested.Any(x => !allowed.ContainsKey(x.ItemId)))
            throw new InvalidOperationException("One or more return lines are not components of this production order.");

        var netIssued = GetIssuedQuantities(db, order.Id);
        var itemIds = requested.Select(x => x.ItemId).ToList();
        var items = db.Items.Where(x => itemIds.Contains(x.Id) && x.IsActive).ToDictionary(x => x.Id);
        if (items.Count != itemIds.Count)
            throw new InvalidOperationException("A return line refers to an inactive or missing item.");

        foreach (var input in requested)
        {
            var availableToReturn = netIssued.GetValueOrDefault(input.ItemId);
            if (input.Quantity > availableToReturn)
                throw new InvalidOperationException($"Return quantity for {items[input.ItemId].Code} exceeds the net quantity issued. Available to return: {availableToReturn:0.###}.");
        }

        var remainingAfterReturn = new Dictionary<int, decimal>(netIssued);
        foreach (var input in requested)
            remainingAfterReturn[input.ItemId] = CalculateNetIssuedQuantity(
                netIssued.GetValueOrDefault(input.ItemId), input.Quantity);

        var produced = GetProducedQuantity(db, order.Id);
        var supported = CalculateMaximumProducibleQuantity(order.PlannedQuantity,
            bom.Lines.Select(line => (remainingAfterReturn.GetValueOrDefault(line.ComponentItemId),
                line.QuantityPer, line.ScrapPercent)));
        if (produced > supported)
            throw new InvalidOperationException($"This return would leave insufficient material to support the {produced:0.###} finished units already received. Maximum supported after return: {supported:0.###}.");

        var movement = CreateMovement(db, "Receipt", returnDate,
            requested.Select(x => (x.ItemId, x.Quantity)), "Production Order " + orderNumber,
            notes ?? "Unused production material returned to stores");
        var document = new ProductionExecutionDocument
        {
            DocumentNumber = NextExecutionNumber(db, "MR", returnDate),
            DocumentType = "Material Return",
            ProductionOrderId = order.Id,
            StockMovementId = movement.Id,
            DocumentDate = returnDate.Date,
            Notes = Clean(notes)
        };
        foreach (var input in requested)
        {
            var item = items[input.ItemId];
            document.Lines.Add(new ProductionExecutionLine
            {
                ItemId = item.Id, ItemCodeSnapshot = item.Code, ItemNameSnapshot = item.Name,
                UnitOfMeasureSnapshot = item.UnitOfMeasure, Quantity = input.Quantity
            });
        }
        db.ProductionExecutionDocuments.Add(document);
        order.Status = "InProgress";
        order.UpdatedAtUtc = DateTime.UtcNow;
        db.SaveChanges();
        tx.Commit();
        return document.DocumentNumber;
    }

    public void CloseOrder(string orderNumber, DateTime closeDate, string? closeOutNotes = null)
    {
        using var db = _factory();
        using var tx = db.Database.BeginTransaction();
        var order = db.ProductionOrders.SingleOrDefault(x => x.OrderNumber == orderNumber)
            ?? throw new InvalidOperationException("Production order was not found.");
        if (order.Status is not ("Released" or "InProgress"))
            throw new InvalidOperationException("Only a released or in-progress production order can be closed.");

        var produced = GetProducedQuantity(db, order.Id);
        var bom = db.BillOfMaterials.AsNoTracking().Include(x => x.Lines)
            .Single(x => x.Id == order.BillOfMaterialId);
        var netIssued = GetIssuedQuantities(db, order.Id);
        var supported = CalculateMaximumProducibleQuantity(order.PlannedQuantity,
            bom.Lines.Select(line => (netIssued.GetValueOrDefault(line.ComponentItemId),
                line.QuantityPer, line.ScrapPercent)));
        ValidateProductionCloseOut(order.PlannedQuantity, produced, supported);

        var audit = $"Controlled close-out: {closeDate:yyyy-MM-dd}";
        if (!string.IsNullOrWhiteSpace(closeOutNotes))
            audit += " — " + closeOutNotes.Trim();
        order.Notes = string.IsNullOrWhiteSpace(order.Notes)
            ? audit
            : (order.Notes.Trim() + Environment.NewLine + audit);
        if (order.Notes.Length > 1000)
            throw new InvalidOperationException("Close-out notes would exceed the 1000-character production order limit.");
        order.Status = "Completed";
        order.UpdatedAtUtc = DateTime.UtcNow;
        db.SaveChanges();
        tx.Commit();
    }

    public IReadOnlyList<ProductionExecutionDocumentRow> GetExecutionRegister(string? orderNumber = null)
    {
        using var db = _factory();
        var query = db.ProductionExecutionDocuments.AsNoTracking().Include(x => x.Lines)
            .Include(x => x.ProductionOrder).AsQueryable();
        if (!string.IsNullOrWhiteSpace(orderNumber))
            query = query.Where(x => x.ProductionOrder!.OrderNumber == orderNumber);
        return query.OrderByDescending(x => x.DocumentDate).ThenByDescending(x => x.Id)
            .Select(x => new ProductionExecutionDocumentRow(x.DocumentNumber, x.DocumentType,
                x.DocumentDate, x.ProductionOrder!.OrderNumber, x.ProductionOrder.FinishedItemNameSnapshot,
                x.Lines.Sum(line => line.Quantity), x.Notes ?? string.Empty)).ToList();
    }

    private static IReadOnlyList<ProductionIssueComponentRow> BuildIssueRows(
        UnitFlow360DbContext db, ProductionOrder order, BillOfMaterial bom)
    {
        var ids = bom.Lines.Select(x => x.ComponentItemId).Distinct().ToList();
        var movements = db.StockMovementLines.AsNoTracking().Where(x => ids.Contains(x.ItemId))
            .Select(x => new { x.ItemId, x.Quantity, Type = x.StockMovement!.MovementType }).ToList();
        var onHand = movements.GroupBy(x => x.ItemId).ToDictionary(g => g.Key, g =>
            g.Sum(x => x.Type is "Opening" or "Receipt" or "Adjustment" or "QuarantineRelease" ? x.Quantity
                : x.Type is "Issue" or "AdjustmentOut" ? -x.Quantity
                : x.Type == "StocktakeDelta" ? x.Quantity : 0m));
        var sales = db.SalesOrderLines.AsNoTracking()
            .Where(x => ids.Contains(x.ItemId)
                && (x.SalesOrder!.Status == "Confirmed" || x.SalesOrder.Status == "PartiallyDispatched"))
            .Select(x => new { x.Id, x.ItemId, x.Quantity }).ToList();
        var salesIds = sales.Select(x => x.Id).ToList();
        var dispatched = db.DispatchLines.AsNoTracking().Where(x => salesIds.Contains(x.SalesOrderLineId))
            .GroupBy(x => x.SalesOrderLineId).Select(g => new { Id = g.Key, Qty = g.Sum(y => y.Quantity) })
            .ToDictionary(x => x.Id, x => x.Qty);
        var reserved = sales.GroupBy(x => x.ItemId)
            .ToDictionary(g => g.Key, g => g.Sum(x => x.Quantity - dispatched.GetValueOrDefault(x.Id)));
        var issued = GetIssuedQuantities(db, order.Id);
        return bom.Lines.OrderBy(x => x.ComponentItemCodeSnapshot).Select(line =>
        {
            var required = ProductionPlanningService.CalculateRequiredQuantity(order.PlannedQuantity,
                line.QuantityPer, line.ScrapPercent);
            var stock = onHand.GetValueOrDefault(line.ComponentItemId);
            var held = reserved.GetValueOrDefault(line.ComponentItemId);
            var available = stock - held;
            var already = issued.GetValueOrDefault(line.ComponentItemId);
            return new ProductionIssueComponentRow(line.ComponentItemId, line.ComponentItemCodeSnapshot,
                line.ComponentItemNameSnapshot, line.UnitOfMeasureSnapshot, required, already,
                Math.Max(0m, required - already), stock, held, available);
        }).ToList();
    }

    private static Dictionary<int, decimal> GetIssuedQuantities(UnitFlow360DbContext db, int productionOrderId)
    {
        var issued = db.ProductionExecutionDocuments.AsNoTracking()
            .Where(x => x.ProductionOrderId == productionOrderId && x.DocumentType == "Material Issue")
            .SelectMany(x => x.Lines.Select(line => new { line.ItemId, line.Quantity }))
            .ToList().GroupBy(x => x.ItemId).ToDictionary(g => g.Key, g => g.Sum(x => x.Quantity));
        var returned = db.ProductionExecutionDocuments.AsNoTracking()
            .Where(x => x.ProductionOrderId == productionOrderId && x.DocumentType == "Material Return")
            .SelectMany(x => x.Lines.Select(line => new { line.ItemId, line.Quantity }))
            .ToList().GroupBy(x => x.ItemId).ToDictionary(g => g.Key, g => g.Sum(x => x.Quantity));
        return issued.ToDictionary(x => x.Key, x => CalculateNetIssuedQuantity(x.Value, returned.GetValueOrDefault(x.Key)));
    }

    public static decimal CalculateNetIssuedQuantity(decimal grossIssued, decimal previouslyReturned)
    {
        if (grossIssued < 0 || previouslyReturned < 0 || previouslyReturned > grossIssued)
            throw new ArgumentOutOfRangeException(nameof(previouslyReturned),
                "Returned quantity must be between zero and the quantity issued.");
        return grossIssued - previouslyReturned;
    }

    public static void ValidateProductionCloseOut(decimal plannedQuantity, decimal producedQuantity,
        decimal materialSupportedQuantity)
    {
        if (plannedQuantity <= 0 || producedQuantity < 0 || materialSupportedQuantity < 0)
            throw new ArgumentOutOfRangeException(nameof(plannedQuantity));
        if (producedQuantity != plannedQuantity)
            throw new InvalidOperationException($"Production cannot be closed until the full planned quantity is received. Planned: {plannedQuantity:0.###}; produced: {producedQuantity:0.###}.");
        if (materialSupportedQuantity < plannedQuantity)
            throw new InvalidOperationException("Net issued materials after returns do not support the completed production quantity.");
    }

    private static decimal GetProducedQuantity(UnitFlow360DbContext db, int productionOrderId)
        => db.ProductionExecutionDocuments.AsNoTracking()
            .Where(x => x.ProductionOrderId == productionOrderId && x.DocumentType == "Finished Receipt")
            .SelectMany(x => x.Lines.Select(line => line.Quantity)).ToList().Sum();

    private static StockMovement CreateMovement(UnitFlow360DbContext db, string type, DateTime date,
        IEnumerable<(int ItemId, decimal Quantity)> entries, string reference, string? notes)
    {
        var requested = entries.ToList();
        var ids = requested.Select(x => x.ItemId).ToList();
        var items = db.Items.Where(x => ids.Contains(x.Id) && x.IsActive).ToDictionary(x => x.Id);
        if (items.Count != ids.Count) throw new InvalidOperationException("A stock movement contains an inactive or missing item.");
        var prefix = $"ST-{date:yyyy}-";
        var last = db.StockMovements.Where(x => x.DocumentNumber.StartsWith(prefix))
            .Select(x => x.DocumentNumber).OrderByDescending(x => x).FirstOrDefault();
        var next = 1;
        if (last is not null && int.TryParse(last[prefix.Length..], out var parsed)) next = parsed + 1;
        var movement = new StockMovement
        {
            DocumentNumber = prefix + next.ToString("D6"), MovementType = type,
            MovementDate = date.Date, Reference = reference, Notes = Clean(notes)
        };
        foreach (var input in requested)
        {
            var item = items[input.ItemId];
            movement.Lines.Add(new StockMovementLine
            {
                ItemId = item.Id, ItemCodeSnapshot = item.Code, ItemNameSnapshot = item.Name,
                UnitOfMeasureSnapshot = item.UnitOfMeasure, Quantity = input.Quantity
            });
        }
        db.StockMovements.Add(movement);
        db.SaveChanges();
        return movement;
    }

    private static string NextExecutionNumber(UnitFlow360DbContext db, string prefixCode, DateTime date)
    {
        var prefix = $"{prefixCode}-{date:yyyy}-";
        var last = db.ProductionExecutionDocuments.Where(x => x.DocumentNumber.StartsWith(prefix))
            .Select(x => x.DocumentNumber).OrderByDescending(x => x).FirstOrDefault();
        var next = 1;
        if (last is not null && int.TryParse(last[prefix.Length..], out var parsed)) next = parsed + 1;
        return prefix + next.ToString("D6");
    }

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
