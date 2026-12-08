using Microsoft.EntityFrameworkCore;
using UnitFlow360.Core.Entities;
using UnitFlow360.Infrastructure.Data;

namespace UnitFlow360.Infrastructure.Services;

public sealed record SalesOrderPartyOption(int Id, string Code, string Name, decimal DefaultDiscountPercent, string? PriceListName);
public sealed record SalesOrderItemOption(int Id, string Code, string Name, string UnitOfMeasure);
public sealed record SalesOrderSummaryRow(int Id, string OrderNumber, DateTime OrderDate, DateTime? RequiredByDate, string PartyCode, string PartyName, string Status, int LineCount, decimal TotalQuantity, decimal GrossAmount, decimal DiscountAmount, decimal NetAmount, bool IsOverdue, int DaysToDue);
public sealed record PartyOrderHistoryRow(string OrderNumber, DateTime OrderDate, DateTime? RequiredByDate, string Status, int LineCount, decimal OrderedQuantity, decimal DispatchedQuantity, decimal PendingQuantity, decimal NetAmount);
public sealed record PendingOrderAgeingRow(string OrderNumber, DateTime OrderDate, string PartyCode, string PartyName, string Status, int LineCount, decimal OrderedQuantity, decimal DispatchedQuantity, decimal PendingQuantity, int AgeDays);
public sealed record PendingItemDemandRow(int ItemId, string ItemCode, string ItemName, string Unit, decimal OrderedQuantity, decimal DispatchedQuantity, decimal PendingQuantity, int OpenOrderCount);
public sealed record StockRequirementRow(int ItemId, string ItemCode, string ItemName, string Unit, decimal PendingDemand, decimal AvailableStock, decimal ShortageQuantity, int OpenOrderCount);

public sealed class SalesOrderService
{
    public string CreateDraft(int partyId, DateTime orderDate, DateTime? requiredByDate,
        string? notes, IEnumerable<SalesOrderLine> lines)
    {
        ArgumentNullException.ThrowIfNull(lines);
        using var db = DatabaseBootstrapper.CreateDbContext();
        using var transaction = db.Database.BeginTransaction();

        var party = db.Parties.SingleOrDefault(x => x.Id == partyId && x.IsActive)
            ?? throw new InvalidOperationException("Select an active customer.");

        var orderYear = orderDate.Year;
        var prefix = $"SO-{orderYear}-";
        var lastNumber = db.SalesOrders
            .Where(x => x.OrderNumber.StartsWith(prefix))
            .Select(x => x.OrderNumber)
            .OrderByDescending(x => x)
            .FirstOrDefault();
        var nextSequence = 1;
        if (lastNumber is not null && int.TryParse(lastNumber[prefix.Length..], out var lastSequence))
            nextSequence = lastSequence + 1;

        var order = new SalesOrder
        {
            OrderNumber = prefix + nextSequence.ToString("D6"),
            PartyId = party.Id,
            PartyCodeSnapshot = party.Code,
            PartyNameSnapshot = party.Name,
            OrderDate = orderDate.Date,
            RequiredByDate = requiredByDate?.Date,
            Notes = Clean(notes),
            Status = "Draft"
        };

        if (requiredByDate.HasValue && requiredByDate.Value.Date < orderDate.Date)
            throw new InvalidOperationException("Required-by date cannot be earlier than the order date.");

        var validatedLines = ValidateLines(db, lines);
        foreach (var line in validatedLines)
            order.Lines.Add(line);

        if (order.Lines.Count == 0)
            throw new InvalidOperationException("Add at least one item to the order.");

        db.SalesOrders.Add(order);
        db.SaveChanges();
        transaction.Commit();
        return order.OrderNumber;
    }

    public void Confirm(string orderNumber)
    {
        if (string.IsNullOrWhiteSpace(orderNumber))
            throw new InvalidOperationException("Order number is required.");

        using var db = DatabaseBootstrapper.CreateDbContext();
        var order = db.SalesOrders.Include(x => x.Lines).SingleOrDefault(x => x.OrderNumber == orderNumber.Trim())
            ?? throw new InvalidOperationException("Order not found.");

        if (order.Status != "Draft")
            throw new InvalidOperationException("Only draft orders can be confirmed.");

        if (!order.Lines.Any())
            throw new InvalidOperationException("An order must contain at least one item.");

        if (order.RequiredByDate.HasValue && order.RequiredByDate.Value.Date < order.OrderDate.Date)
            throw new InvalidOperationException("Required-by date cannot be earlier than the order date.");
        ValidateAvailableStock(db, order);
        order.Status = "Confirmed";
        order.ConfirmedAtUtc = DateTime.UtcNow;
        order.UpdatedAtUtc = DateTime.UtcNow;
        db.SaveChanges();
    }

    public IReadOnlyList<SalesOrder> GetOrders(string? search = null, int? partyId = null)
    {
        using var db = DatabaseBootstrapper.CreateDbContext();
        var query = db.SalesOrders.AsNoTracking().Include(x => x.Lines).AsQueryable();
        if (partyId.HasValue) query = query.Where(x => x.PartyId == partyId.Value);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLowerInvariant();
            query = query.Where(x => x.OrderNumber.ToLower().Contains(term)
                || x.PartyNameSnapshot.ToLower().Contains(term)
                || x.PartyCodeSnapshot.ToLower().Contains(term));
        }
        return query.OrderByDescending(x => x.OrderDate).ThenByDescending(x => x.Id).ToList();
    }


    public IReadOnlyList<SalesOrderSummaryRow> GetOrderSummaries(string? search = null, string status = "All", DateTime? fromDate = null, DateTime? toDate = null)
    {
        using var db = DatabaseBootstrapper.CreateDbContext();
        var query = db.SalesOrders.AsNoTracking().Include(x => x.Lines).AsQueryable();
        if (fromDate.HasValue) query = query.Where(x => x.OrderDate >= fromDate.Value.Date);
        if (toDate.HasValue) query = query.Where(x => x.OrderDate < toDate.Value.Date.AddDays(1));
        if (!string.IsNullOrWhiteSpace(status) && status != "All") query = query.Where(x => x.Status == status);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLowerInvariant();
            query = query.Where(x => x.OrderNumber.ToLower().Contains(term) || x.PartyCodeSnapshot.ToLower().Contains(term) || x.PartyNameSnapshot.ToLower().Contains(term));
        }
        return query.OrderByDescending(x => x.OrderDate).ThenByDescending(x => x.Id).AsEnumerable().Select(BuildSummary).ToList();
    }

    public static SalesOrderSummaryRow BuildSummary(SalesOrder order)
    {
        ArgumentNullException.ThrowIfNull(order);
        var lines = order.Lines ?? new List<SalesOrderLine>();
        var gross = lines.Sum(x => x.Quantity * x.UnitPrice);
        var discount = lines.Sum(x => x.Quantity * x.UnitPrice * x.DiscountPercent / 100m);
        var today = DateTime.Today;
        var due = order.RequiredByDate?.Date;
        var overdue = order.Status is "Confirmed" or "PartiallyDispatched" && due.HasValue && due.Value < today;
        var daysToDue = due.HasValue ? (due.Value - today).Days : 0;
        return new SalesOrderSummaryRow(order.Id, order.OrderNumber, order.OrderDate, order.RequiredByDate,
            order.PartyCodeSnapshot, order.PartyNameSnapshot, order.Status, lines.Count, lines.Sum(x => x.Quantity),
            decimal.Round(gross, 2), decimal.Round(discount, 2), decimal.Round(gross - discount, 2), overdue, daysToDue);
    }


    public IReadOnlyList<PartyOrderHistoryRow> GetPartyOrderHistory(int partyId)
    {
        using var db = DatabaseBootstrapper.CreateDbContext();
        var orders = db.SalesOrders.AsNoTracking().Include(x => x.Lines)
            .Where(x => x.PartyId == partyId)
            .OrderByDescending(x => x.OrderDate).ThenByDescending(x => x.Id).ToList();
        var lineIds = orders.SelectMany(x => x.Lines).Select(x => x.Id).ToList();
        var dispatched = db.DispatchLines.AsNoTracking().Where(x => lineIds.Contains(x.SalesOrderLineId))
            .GroupBy(x => x.SalesOrderLineId)
            .Select(g => new { LineId = g.Key, Quantity = g.Sum(y => y.Quantity) })
            .ToDictionary(x => x.LineId, x => x.Quantity);
        return orders.Select(order =>
        {
            var ordered = order.Lines.Sum(line => line.Quantity);
            var sent = order.Lines.Sum(line => dispatched.GetValueOrDefault(line.Id));
            var gross = order.Lines.Sum(line => line.Quantity * line.UnitPrice);
            var discount = order.Lines.Sum(line => line.Quantity * line.UnitPrice * line.DiscountPercent / 100m);
            return new PartyOrderHistoryRow(order.OrderNumber, order.OrderDate, order.RequiredByDate,
                order.Status, order.Lines.Count, ordered, sent, Math.Max(0m, ordered - sent),
                decimal.Round(gross - discount, 2));
        }).ToList();
    }

    public IReadOnlyList<PendingItemDemandRow> GetPendingItemDemand(string? search = null)
    {
        using var db = DatabaseBootstrapper.CreateDbContext();
        var orders = db.SalesOrders.AsNoTracking().Include(x => x.Lines)
            .Where(x => x.Status == "Confirmed" || x.Status == "PartiallyDispatched")
            .ToList();
        var lineIds = orders.SelectMany(x => x.Lines).Select(x => x.Id).ToList();
        var dispatched = db.DispatchLines.AsNoTracking().Where(x => lineIds.Contains(x.SalesOrderLineId))
            .GroupBy(x => x.SalesOrderLineId)
            .Select(g => new { LineId = g.Key, Quantity = g.Sum(y => y.Quantity) })
            .ToDictionary(x => x.LineId, x => x.Quantity);
        return BuildPendingItemDemand(orders, dispatched, search);
    }

    public static IReadOnlyList<PendingItemDemandRow> BuildPendingItemDemand(
        IEnumerable<SalesOrder> orders, IReadOnlyDictionary<int, decimal> dispatched, string? search = null)
    {
        ArgumentNullException.ThrowIfNull(orders);
        ArgumentNullException.ThrowIfNull(dispatched);
        var lines = orders.SelectMany(order => order.Lines.Select(line => new
        {
            OrderNumber = order.OrderNumber,
            Line = line,
            Dispatched = dispatched.GetValueOrDefault(line.Id),
            Pending = Math.Max(0m, line.Quantity - dispatched.GetValueOrDefault(line.Id))
        }));
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            lines = lines.Where(x => x.Line.ItemCodeSnapshot.Contains(term, StringComparison.OrdinalIgnoreCase)
                || x.Line.ItemNameSnapshot.Contains(term, StringComparison.OrdinalIgnoreCase));
        }
        // Keep different historical units separate; otherwise a changed item unit could mix unlike quantities.
        return lines.GroupBy(x => new { x.Line.ItemId, x.Line.UnitOfMeasureSnapshot })
            .Select(group =>
            {
                var first = group.First().Line;
                var pending = group.Sum(x => x.Pending);
                var openOrders = group.Where(x => x.Pending > 0).Select(x => x.OrderNumber).Distinct().Count();
                return new PendingItemDemandRow(first.ItemId, first.ItemCodeSnapshot, first.ItemNameSnapshot,
                    first.UnitOfMeasureSnapshot, group.Sum(x => x.Line.Quantity), group.Sum(x => x.Dispatched),
                    pending, openOrders);
            })
            .Where(x => x.PendingQuantity > 0)
            .OrderBy(x => x.ItemCode).ThenBy(x => x.Unit).ToList();
    }

    public IReadOnlyList<StockRequirementRow> GetStockRequirement(string? search = null)
    {
        var demand = GetPendingItemDemand(search);
        var balances = new InventoryService().GetBalances(search)
            .ToDictionary(x => x.ItemId, x => x.Available);
        return BuildStockRequirement(demand, balances);
    }

    public static IReadOnlyList<StockRequirementRow> BuildStockRequirement(
        IEnumerable<PendingItemDemandRow> demand, IReadOnlyDictionary<int, decimal> availableStock)
    {
        ArgumentNullException.ThrowIfNull(demand);
        ArgumentNullException.ThrowIfNull(availableStock);
        return demand.Select(row =>
        {
            var available = Math.Max(0m, availableStock.GetValueOrDefault(row.ItemId));
            var shortage = Math.Max(0m, row.PendingQuantity - available);
            return new StockRequirementRow(row.ItemId, row.ItemCode, row.ItemName, row.Unit,
                row.PendingQuantity, available, shortage, row.OpenOrderCount);
        }).Where(x => x.ShortageQuantity > 0)
          .OrderByDescending(x => x.ShortageQuantity).ThenBy(x => x.ItemCode).ThenBy(x => x.Unit).ToList();
    }

    public IReadOnlyList<PendingOrderAgeingRow> GetPendingOrdersAtLeastDaysOld(int minimumAgeDays = 15)
    {
        if (minimumAgeDays < 0) throw new ArgumentOutOfRangeException(nameof(minimumAgeDays));
        using var db = DatabaseBootstrapper.CreateDbContext();
        var orders = db.SalesOrders.AsNoTracking().Include(x => x.Lines)
            .Where(x => x.Status == "Confirmed" || x.Status == "PartiallyDispatched")
            .OrderBy(x => x.OrderDate).ThenBy(x => x.Id).ToList();
        var lineIds = orders.SelectMany(x => x.Lines).Select(x => x.Id).ToList();
        var dispatched = db.DispatchLines.AsNoTracking().Where(x => lineIds.Contains(x.SalesOrderLineId))
            .GroupBy(x => x.SalesOrderLineId)
            .Select(g => new { LineId = g.Key, Quantity = g.Sum(y => y.Quantity) })
            .ToDictionary(x => x.LineId, x => x.Quantity);
        return BuildPendingOrderAgeing(orders, dispatched, DateTime.Today, minimumAgeDays);
    }

    public static IReadOnlyList<PendingOrderAgeingRow> BuildPendingOrderAgeing(
        IEnumerable<SalesOrder> orders, IReadOnlyDictionary<int, decimal> dispatched,
        DateTime asOfDate, int minimumAgeDays = 15)
    {
        ArgumentNullException.ThrowIfNull(orders);
        ArgumentNullException.ThrowIfNull(dispatched);
        if (minimumAgeDays < 0) throw new ArgumentOutOfRangeException(nameof(minimumAgeDays));

        var today = asOfDate.Date;
        var cutoff = today.AddDays(-minimumAgeDays);
        return orders
            .Where(order => order.Status is "Confirmed" or "PartiallyDispatched")
            .Select(order =>
            {
                var ordered = order.Lines.Sum(line => line.Quantity);
                var sent = order.Lines.Sum(line => dispatched.GetValueOrDefault(line.Id));
                var pending = Math.Max(0m, ordered - sent);
                return new PendingOrderAgeingRow(order.OrderNumber, order.OrderDate, order.PartyCodeSnapshot,
                    order.PartyNameSnapshot, order.Status, order.Lines.Count, ordered, sent, pending,
                    Math.Max(0, (today - order.OrderDate.Date).Days));
            })
            .Where(x => x.PendingQuantity > 0 && x.OrderDate.Date <= cutoff)
            .OrderByDescending(x => x.AgeDays).ThenBy(x => x.OrderDate).ToList();
    }
    public IReadOnlyList<SalesOrderPartyOption> GetActiveParties()
    {
        using var db = DatabaseBootstrapper.CreateDbContext();
        return db.Parties.AsNoTracking().Where(x => x.IsActive).OrderBy(x => x.Name)
            .Select(x => new SalesOrderPartyOption(x.Id, x.Code, x.Name, x.DefaultDiscountPercent, x.PriceListName)).ToList();
    }

    public decimal? GetPriceListPrice(int partyId, int itemId)
    {
        using var db = DatabaseBootstrapper.CreateDbContext();
        var priceListName = db.Parties.AsNoTracking()
            .Where(x => x.Id == partyId && x.IsActive)
            .Select(x => x.PriceListName).SingleOrDefault();
        if (string.IsNullOrWhiteSpace(priceListName)) return null;
        return db.PriceListEntries.AsNoTracking()
            .Where(x => x.PriceListName == priceListName.Trim() && x.ItemId == itemId)
            .Select(x => (decimal?)x.UnitPrice).SingleOrDefault();
    }

    public IReadOnlyList<SalesOrderItemOption> GetActiveItems()
    {
        using var db = DatabaseBootstrapper.CreateDbContext();
        return db.Items.AsNoTracking().Where(x => x.IsActive).OrderBy(x => x.Code)
            .Select(x => new SalesOrderItemOption(x.Id, x.Code, x.Name, x.UnitOfMeasure)).ToList();
    }

    public SalesOrder? GetOrder(string orderNumber)
    {
        if (string.IsNullOrWhiteSpace(orderNumber)) return null;
        using var db = DatabaseBootstrapper.CreateDbContext();
        return db.SalesOrders.AsNoTracking().Include(x => x.Lines)
            .SingleOrDefault(x => x.OrderNumber == orderNumber.Trim());
    }

    public void UpdateDraft(string orderNumber, int partyId, DateTime orderDate,
        DateTime? requiredByDate, string? notes, IEnumerable<SalesOrderLine> lines)
    {
        ArgumentNullException.ThrowIfNull(lines);
        using var db = DatabaseBootstrapper.CreateDbContext();
        using var transaction = db.Database.BeginTransaction();
        var order = db.SalesOrders.Include(x => x.Lines)
            .SingleOrDefault(x => x.OrderNumber == orderNumber.Trim())
            ?? throw new InvalidOperationException("Order not found.");
        if (order.Status != "Draft") throw new InvalidOperationException("Only draft orders can be edited.");
        var party = db.Parties.SingleOrDefault(x => x.Id == partyId && x.IsActive)
            ?? throw new InvalidOperationException("Select an active customer.");
        if (requiredByDate.HasValue && requiredByDate.Value.Date < orderDate.Date)
            throw new InvalidOperationException("Required-by date cannot be earlier than the order date.");
        var requested = ValidateLines(db, lines);
        foreach (var oldLine in order.Lines.ToList()) db.SalesOrderLines.Remove(oldLine);
        order.Lines.Clear();
        foreach (var line in requested) order.Lines.Add(line);
        order.PartyId = party.Id;
        order.PartyCodeSnapshot = party.Code;
        order.PartyNameSnapshot = party.Name;
        order.OrderDate = orderDate.Date;
        order.RequiredByDate = requiredByDate?.Date;
        order.Notes = Clean(notes);
        order.UpdatedAtUtc = DateTime.UtcNow;
        db.SaveChanges();
        transaction.Commit();
    }

    public static bool IsConfirmedOrderAmendable(string status, bool hasDispatches)
        => status == "Confirmed" && !hasDispatches;

    public static bool IsSamePartyForAmendment(int originalPartyId, int requestedPartyId)
        => originalPartyId == requestedPartyId;

    public bool CanAmendConfirmedOrder(string orderNumber)
    {
        if (string.IsNullOrWhiteSpace(orderNumber)) return false;
        using var db = DatabaseBootstrapper.CreateDbContext();
        var order = db.SalesOrders.Include(x => x.Lines)
            .SingleOrDefault(x => x.OrderNumber == orderNumber.Trim());
        if (order is null || order.Status != "Confirmed") return false;
        var lineIds = order.Lines.Select(x => x.Id).ToList();
        return !db.DispatchLines.Any(x => lineIds.Contains(x.SalesOrderLineId));
    }

    public void AmendConfirmed(string orderNumber, int partyId, DateTime orderDate,
        DateTime? requiredByDate, string? notes, IEnumerable<SalesOrderLine> lines)
    {
        ArgumentNullException.ThrowIfNull(lines);
        if (string.IsNullOrWhiteSpace(orderNumber))
            throw new InvalidOperationException("Order number is required.");

        using var db = DatabaseBootstrapper.CreateDbContext();
        using var transaction = db.Database.BeginTransaction();
        var order = db.SalesOrders.Include(x => x.Lines)
            .SingleOrDefault(x => x.OrderNumber == orderNumber.Trim())
            ?? throw new InvalidOperationException("Order not found.");

        var dispatchedLineIds = order.Lines.Select(x => x.Id).ToList();
        var hasDispatches = db.DispatchLines.Any(x => dispatchedLineIds.Contains(x.SalesOrderLineId));
        if (!IsConfirmedOrderAmendable(order.Status, hasDispatches))
            throw new InvalidOperationException("Only confirmed orders with no dispatches can be amended. Orders with any dispatch history must be completed or cancelled.");

        var party = db.Parties.SingleOrDefault(x => x.Id == partyId && x.IsActive)
            ?? throw new InvalidOperationException("Select an active customer.");
        if (!IsSamePartyForAmendment(order.PartyId, party.Id))
            throw new InvalidOperationException("The customer cannot be changed after an order is confirmed. Cancel the order and create a new one for a different customer.");
        if (requiredByDate.HasValue && requiredByDate.Value.Date < orderDate.Date)
            throw new InvalidOperationException("Required-by date cannot be earlier than the order date.");

        var requested = ValidateLines(db, lines);
        foreach (var oldLine in order.Lines.ToList()) db.SalesOrderLines.Remove(oldLine);
        order.Lines.Clear();
        foreach (var line in requested) order.Lines.Add(line);

        order.PartyId = party.Id;
        order.PartyCodeSnapshot = party.Code;
        order.PartyNameSnapshot = party.Name;
        order.OrderDate = orderDate.Date;
        order.RequiredByDate = requiredByDate?.Date;
        order.Notes = Clean(notes);
        order.UpdatedAtUtc = DateTime.UtcNow;

        // Re-check stock against other reservations before persisting the amendment.
        ValidateAvailableStock(db, order);
        db.SaveChanges();
        transaction.Commit();
    }

    public void Cancel(string orderNumber, string? reason = null)
    {
        if (string.IsNullOrWhiteSpace(orderNumber)) throw new InvalidOperationException("Order number is required.");
        using var db = DatabaseBootstrapper.CreateDbContext();
        var order = db.SalesOrders.SingleOrDefault(x => x.OrderNumber == orderNumber.Trim())
            ?? throw new InvalidOperationException("Order not found.");
        if (order.Status == "Cancelled") throw new InvalidOperationException("This order is already cancelled.");
        if (order.Status is not ("Draft" or "Confirmed" or "PartiallyDispatched"))
            throw new InvalidOperationException("Only draft, confirmed, or partially dispatched orders can be cancelled. A fully dispatched order cannot be cancelled.");
        var cleanReason = NormalizeCancellationReason(reason);
        order.Status = "Cancelled";
        var cancellationNote = "Cancellation: " + cleanReason;
        order.Notes = string.IsNullOrWhiteSpace(order.Notes) ? cancellationNote
            : order.Notes + Environment.NewLine + cancellationNote;
        order.UpdatedAtUtc = DateTime.UtcNow;
        db.SaveChanges();
    }

    private static List<SalesOrderLine> ValidateLines(UnitFlow360DbContext db, IEnumerable<SalesOrderLine> lines)
    {
        var requested = lines.ToList();
        if (requested.Count == 0) throw new InvalidOperationException("Add at least one item to the order.");
        if (requested.Any(x => x.Quantity <= 0 || decimal.Round(x.Quantity, 3) != x.Quantity))
            throw new InvalidOperationException("Each quantity must be greater than zero and have no more than 3 decimal places.");
        if (requested.Any(x => x.UnitPrice < 0 || decimal.Round(x.UnitPrice, 2) != x.UnitPrice))
            throw new InvalidOperationException("Unit price must be zero or greater and have no more than 2 decimal places.");
        if (requested.Any(x => x.DiscountPercent is < 0 or > 100 || decimal.Round(x.DiscountPercent, 2) != x.DiscountPercent))
            throw new InvalidOperationException("Discount must be between 0 and 100 percent, with no more than 2 decimal places.");
        if (requested.GroupBy(x => x.ItemId).Any(g => g.Count() > 1))
            throw new InvalidOperationException("An item can appear only once in an order. Combine its quantity into one line.");
        var itemIds = requested.Select(x => x.ItemId).Distinct().ToList();
        var items = db.Items.Where(x => itemIds.Contains(x.Id) && x.IsActive).ToDictionary(x => x.Id);
        if (items.Count != itemIds.Count) throw new InvalidOperationException("An order line refers to an inactive or missing item.");
        return requested.Select(x =>
        {
            var item = items[x.ItemId];
            return new SalesOrderLine
            {
                ItemId = item.Id, ItemCodeSnapshot = item.Code, ItemNameSnapshot = item.Name,
                UnitOfMeasureSnapshot = item.UnitOfMeasure, Quantity = x.Quantity,
                UnitPrice = x.UnitPrice, DiscountPercent = x.DiscountPercent
            };
        }).ToList();
    }

    private static void ValidateAvailableStock(UnitFlow360DbContext db, SalesOrder order)
    {
        var quantities = order.Lines.GroupBy(x => x.ItemId).ToDictionary(g => g.Key, g => g.Sum(x => x.Quantity));
        var ids = quantities.Keys.ToList();
        var movements = db.StockMovementLines.AsNoTracking().Where(x => ids.Contains(x.ItemId))
            .Select(x => new { x.ItemId, x.Quantity, Type = x.StockMovement!.MovementType }).ToList();
        var onHand = movements.GroupBy(x => x.ItemId).ToDictionary(g => g.Key,
            g => g.Sum(x => x.Type is "Opening" or "Receipt" or "Adjustment" ? x.Quantity
                : x.Type is "Issue" or "AdjustmentOut" ? -x.Quantity : 0m));
        var reserved = db.SalesOrderLines.AsNoTracking()
            .Where(x => ids.Contains(x.ItemId) && x.SalesOrderId != order.Id && (x.SalesOrder!.Status == "Confirmed" || x.SalesOrder.Status == "PartiallyDispatched"))
            .GroupBy(x => x.ItemId).Select(g => new { ItemId = g.Key, Quantity = g.Sum(x => x.Quantity) })
            .ToDictionary(x => x.ItemId, x => x.Quantity);
        foreach (var (itemId, quantity) in quantities)
        {
            var available = onHand.GetValueOrDefault(itemId) - reserved.GetValueOrDefault(itemId);
            if (quantity > available)
                throw new InvalidOperationException($"Insufficient available stock for item ID {itemId}. Available: {available:0.###}; order quantity: {quantity:0.###}.");
        }
    }

    public static string NormalizeCancellationReason(string? reason)
    {
        if (string.IsNullOrWhiteSpace(reason))
            throw new InvalidOperationException("Enter a cancellation reason.");
        var value = reason.Trim();
        if (value.Length > 300)
            throw new InvalidOperationException("Cancellation reason cannot exceed 300 characters.");
        return value;
    }

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}