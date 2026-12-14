using Microsoft.EntityFrameworkCore;
using UnitFlow360.Core.Entities;
using UnitFlow360.Infrastructure.Data;

namespace UnitFlow360.Infrastructure.Services;

public sealed record InventoryBalanceRow(int ItemId, string ItemCode, string ItemName,
    string CategoryName, string UnitOfMeasure, decimal OnHand, decimal Reserved,
    decimal Available, decimal ReorderLevel, decimal TargetStockLevel, string Status);
public sealed record InventoryItemOption(int Id, string DisplayName);
public sealed record QuarantinedInventoryRow(int ItemId, string ItemCode, string ItemName,
    string UnitOfMeasure, decimal QuarantinedQuantity);
public sealed record StockLedgerRow(string DocumentNumber, DateTime MovementDate,
    string MovementType, string Reference, int LineCount, string Notes);
public sealed record StockMovementRegisterRow(DateTime MovementDate, string DocumentNumber,
    string MovementType, string ItemCode, string ItemName, string UnitOfMeasure,
    decimal Quantity, string Reference, string Notes);
public sealed record ItemStockLedgerRow(DateTime MovementDate, string DocumentNumber,
    string MovementType, string Reference, decimal StockIn, decimal StockOut, decimal Balance, string Notes);

public sealed class InventoryService
{
    private readonly Func<UnitFlow360DbContext> _contextFactory;
    public InventoryService() : this(DatabaseBootstrapper.CreateDbContext) { }
    public InventoryService(Func<UnitFlow360DbContext> contextFactory)
        => _contextFactory = contextFactory ?? throw new ArgumentNullException(nameof(contextFactory));
    private UnitFlow360DbContext CreateContext() => _contextFactory();

    public IReadOnlyList<InventoryBalanceRow> GetBalances(string? search = null, string statusFilter = "All")
    {
        using var db = CreateContext();
        var items = db.Items.AsNoTracking().Include(x => x.Category)
            .Where(x => x.IsActive).OrderBy(x => x.Code).ToList();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            items = items.Where(x => x.Code.Contains(term, StringComparison.OrdinalIgnoreCase)
                || x.Name.Contains(term, StringComparison.OrdinalIgnoreCase)).ToList();
        }
        var ids = items.Select(x => x.Id).ToList();
        var lines = db.StockMovementLines.AsNoTracking().Where(x => ids.Contains(x.ItemId))
            .Select(x => new { x.ItemId, x.Quantity, Type = x.StockMovement!.MovementType }).ToList();
        var balances = lines.GroupBy(x => x.ItemId).ToDictionary(g => g.Key,
            g => g.Sum(x => x.Type is "Opening" or "Receipt" or "Adjustment" or "QuarantineRelease"
                ? x.Quantity : x.Type is "Issue" or "AdjustmentOut" ? -x.Quantity : 0m));
        var orderLines = db.SalesOrderLines.AsNoTracking()
            .Where(x => ids.Contains(x.ItemId) && (x.SalesOrder!.Status == "Confirmed" || x.SalesOrder.Status == "PartiallyDispatched"))
            .Select(x => new { x.Id, x.ItemId, x.Quantity }).ToList();
        var orderLineIds = orderLines.Select(x => x.Id).ToList();
        var dispatched = db.DispatchLines.AsNoTracking().Where(x => orderLineIds.Contains(x.SalesOrderLineId))
            .GroupBy(x => x.SalesOrderLineId).Select(g => new { Id = g.Key, Quantity = g.Sum(x => x.Quantity) })
            .ToDictionary(x => x.Id, x => x.Quantity);
        var reservations = orderLines.GroupBy(x => x.ItemId).ToDictionary(g => g.Key,
            g => g.Sum(x => x.Quantity - dispatched.GetValueOrDefault(x.Id)));
        var rows = items.Select(x =>
        {
            var onHand = balances.GetValueOrDefault(x.Id);
            var reserved = reservations.GetValueOrDefault(x.Id);
            var available = onHand - reserved;
            var state = onHand <= 0 ? "Out of stock"
                : x.ReorderLevel > 0 && available <= x.ReorderLevel ? "Reorder"
                : "In stock";
            return new InventoryBalanceRow(x.Id, x.Code, x.Name, x.Category?.Name ?? "",
                x.UnitOfMeasure, onHand, reserved, available, x.ReorderLevel, x.TargetStockLevel, state);
        });
        return statusFilter switch
        {
            "Reorder required" => rows.Where(x => x.Status == "Reorder").ToList(),
            "Out of stock" => rows.Where(x => x.Status == "Out of stock").ToList(),
            "In stock" => rows.Where(x => x.Status == "In stock").ToList(),
            _ => rows.ToList()
        };
    }

    public IReadOnlyList<QuarantinedInventoryRow> GetQuarantinedBalances(string? search = null)
    {
        using var db = CreateContext();
        var items = db.Items.AsNoTracking().Where(x => x.IsActive).OrderBy(x => x.Code).ToList();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            items = items.Where(x => x.Code.Contains(term, StringComparison.OrdinalIgnoreCase)
                || x.Name.Contains(term, StringComparison.OrdinalIgnoreCase)).ToList();
        }
        var ids = items.Select(x => x.Id).ToList();
        var movements = db.StockMovementLines.AsNoTracking().Where(x => ids.Contains(x.ItemId))
            .Select(x => new { x.ItemId, x.Quantity, Type = x.StockMovement!.MovementType }).ToList();
        var balances = movements.GroupBy(x => x.ItemId).ToDictionary(g => g.Key,
            g => g.Sum(x => x.Type == "Quarantine" ? x.Quantity
                : x.Type == "QuarantineRelease" ? -x.Quantity : 0m));
        return items.Select(x => new QuarantinedInventoryRow(x.Id, x.Code, x.Name,
                x.UnitOfMeasure, balances.GetValueOrDefault(x.Id)))
            .Where(x => x.QuarantinedQuantity > 0)
            .OrderBy(x => x.ItemCode).ToList();
    }

    public string ReleaseQuarantinedStock(DateTime releaseDate,
        IEnumerable<(int ItemId, decimal Quantity)> entries, string? reference = null, string? notes = null)
    {
        ArgumentNullException.ThrowIfNull(entries);
        var requested = entries.ToList();
        if (requested.Count == 0) throw new InvalidOperationException("Enter at least one quarantine quantity to release.");
        if (requested.Any(x => x.ItemId <= 0 || x.Quantity <= 0 || decimal.Round(x.Quantity, 3) != x.Quantity))
            throw new InvalidOperationException("Release quantities must be positive and have at most 3 decimal places.");
        if (requested.GroupBy(x => x.ItemId).Any(g => g.Count() > 1))
            throw new InvalidOperationException("An item can appear only once in a quarantine release.");

        using var db = CreateContext();
        using var transaction = db.Database.BeginTransaction();
        var ids = requested.Select(x => x.ItemId).ToList();
        var items = db.Items.Where(x => ids.Contains(x.Id) && x.IsActive).ToDictionary(x => x.Id);
        if (items.Count != ids.Count)
            throw new InvalidOperationException("A release line refers to an inactive or missing item.");

        var movements = db.StockMovementLines.Where(x => ids.Contains(x.ItemId))
            .Select(x => new { x.ItemId, x.Quantity, Type = x.StockMovement!.MovementType }).ToList();
        var quarantineBalances = movements.GroupBy(x => x.ItemId).ToDictionary(g => g.Key,
            g => g.Sum(x => x.Type == "Quarantine" ? x.Quantity
                : x.Type == "QuarantineRelease" ? -x.Quantity : 0m));
        foreach (var entry in requested)
        {
            var available = quarantineBalances.GetValueOrDefault(entry.ItemId);
            if (entry.Quantity > available)
                throw new InvalidOperationException($"Release quantity exceeds quarantine balance for {items[entry.ItemId].Code}. Quarantined: {available:0.###}; requested: {entry.Quantity:0.###}.");
        }

        var prefix = $"ST-{releaseDate:yyyy}-";
        var last = db.StockMovements.Where(x => x.DocumentNumber.StartsWith(prefix))
            .Select(x => x.DocumentNumber).OrderByDescending(x => x).FirstOrDefault();
        var sequence = 1;
        if (last is not null && int.TryParse(last[prefix.Length..], out var parsed)) sequence = parsed + 1;
        var movement = new StockMovement
        {
            DocumentNumber = prefix + sequence.ToString("D6"),
            MovementType = "QuarantineRelease",
            MovementDate = releaseDate.Date,
            Reference = Clean(reference),
            Notes = Clean(notes) ?? "Released from quarantine into usable inventory"
        };
        foreach (var entry in requested)
        {
            var item = items[entry.ItemId];
            movement.Lines.Add(new StockMovementLine
            {
                ItemId = item.Id, ItemCodeSnapshot = item.Code, ItemNameSnapshot = item.Name,
                UnitOfMeasureSnapshot = item.UnitOfMeasure, Quantity = entry.Quantity
            });
        }
        db.StockMovements.Add(movement);
        db.SaveChanges();
        transaction.Commit();
        return movement.DocumentNumber;
    }

    public IReadOnlyList<InventoryItemOption> GetActiveItems()
    {
        using var db = CreateContext();
        return db.Items.AsNoTracking().Where(x => x.IsActive).OrderBy(x => x.Code)
            .Select(x => new InventoryItemOption(x.Id, x.Code + " - " + x.Name)).ToList();
    }

    public IReadOnlyList<StockLedgerRow> GetLedgerRows()
    {
        using var db = CreateContext();
        return db.StockMovements.AsNoTracking().OrderByDescending(x => x.MovementDate)
            .ThenByDescending(x => x.Id).Select(x => new StockLedgerRow(x.DocumentNumber,
                x.MovementDate, x.MovementType, x.Reference ?? "", x.Lines.Count, x.Notes ?? "")).ToList();
    }


    public IReadOnlyList<StockMovementRegisterRow> GetMovementRegister(string? search = null,
        string movementType = "All", DateTime? fromDate = null, DateTime? toDate = null)
    {
        if (fromDate.HasValue && toDate.HasValue && fromDate.Value.Date > toDate.Value.Date)
            throw new InvalidOperationException("The start date cannot be later than the end date.");

        using var db = CreateContext();
        var query = db.StockMovementLines.AsNoTracking()
            .Include(x => x.StockMovement)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(movementType) && movementType != "All")
            query = query.Where(x => x.StockMovement!.MovementType == movementType);
        if (fromDate.HasValue)
        {
            var start = fromDate.Value.Date;
            query = query.Where(x => x.StockMovement!.MovementDate >= start);
        }
        if (toDate.HasValue)
        {
            var endExclusive = toDate.Value.Date.AddDays(1);
            query = query.Where(x => x.StockMovement!.MovementDate < endExclusive);
        }

        var rows = query
            .OrderByDescending(x => x.StockMovement!.MovementDate)
            .ThenByDescending(x => x.StockMovement!.DocumentNumber)
            .ThenBy(x => x.ItemCodeSnapshot)
            .Select(x => new StockMovementRegisterRow(
                x.StockMovement!.MovementDate, x.StockMovement.DocumentNumber,
                x.StockMovement.MovementType, x.ItemCodeSnapshot, x.ItemNameSnapshot,
                x.UnitOfMeasureSnapshot, x.Quantity, x.StockMovement.Reference ?? "",
                x.StockMovement.Notes ?? ""))
            .ToList();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            rows = rows.Where(x => x.DocumentNumber.Contains(term, StringComparison.OrdinalIgnoreCase)
                || x.ItemCode.Contains(term, StringComparison.OrdinalIgnoreCase)
                || x.ItemName.Contains(term, StringComparison.OrdinalIgnoreCase)
                || x.Reference.Contains(term, StringComparison.OrdinalIgnoreCase)
                || x.Notes.Contains(term, StringComparison.OrdinalIgnoreCase)).ToList();
        }
        return rows;
    }

    public IReadOnlyList<ItemStockLedgerRow> GetItemLedger(int itemId)
    {
        using var db = CreateContext();
        var exists = db.Items.Any(x => x.Id == itemId);
        if (!exists) throw new InvalidOperationException("The selected item could not be found.");

        var entries = db.StockMovementLines.AsNoTracking()
            .Where(x => x.ItemId == itemId)
            .Select(x => new
            {
                x.Quantity,
                x.StockMovement!.DocumentNumber,
                x.StockMovement.MovementDate,
                x.StockMovement.MovementType,
                Reference = x.StockMovement.Reference ?? "",
                Notes = x.StockMovement.Notes ?? "",
                x.StockMovement.Id
            })
            .OrderBy(x => x.MovementDate).ThenBy(x => x.Id)
            .ToList();

        var balance = 0m;
        var rows = new List<ItemStockLedgerRow>(entries.Count);
        foreach (var entry in entries)
        {
            var stockIn = entry.MovementType is "Opening" or "Receipt" or "Adjustment" or "QuarantineRelease" ? entry.Quantity : 0m;
            var stockOut = entry.MovementType is "Issue" or "AdjustmentOut" ? entry.Quantity : 0m;
            balance += stockIn - stockOut;
            rows.Add(new ItemStockLedgerRow(entry.MovementDate, entry.DocumentNumber,
                entry.MovementType, entry.Reference, stockIn, stockOut, balance, entry.Notes));
        }
        return rows;
    }

    public string PostMovement(string movementType, DateTime movementDate,
        IEnumerable<(int ItemId, decimal Quantity)> entries, string? reference = null, string? notes = null)
    {
        ArgumentNullException.ThrowIfNull(entries);
        var type = (movementType ?? string.Empty).Trim();
        if (type is not ("Opening" or "Receipt" or "Issue" or "Adjustment" or "AdjustmentOut"))
            throw new InvalidOperationException("Select Opening, Receipt, Issue or Adjustment.");
        var requested = entries.ToList();
        if (requested.Count == 0) throw new InvalidOperationException("Add at least one stock line.");
        if (requested.Any(x => x.Quantity <= 0)) throw new InvalidOperationException("Quantity must be greater than zero.");
        if (requested.Any(x => decimal.Round(x.Quantity, 3) != x.Quantity))
            throw new InvalidOperationException("Quantity can have a maximum of 3 decimal places.");
        if (requested.GroupBy(x => x.ItemId).Any(g => g.Count() > 1))
            throw new InvalidOperationException("An item can appear only once in a stock document.");

        using var db = CreateContext();
        using var transaction = db.Database.BeginTransaction();
        var itemIds = requested.Select(x => x.ItemId).ToList();
        var items = db.Items.Where(x => itemIds.Contains(x.Id) && x.IsActive).ToDictionary(x => x.Id);
        if (items.Count != itemIds.Count)
            throw new InvalidOperationException("A stock line refers to an inactive or missing item.");
        if (type is "Issue" or "AdjustmentOut")
        {
            var oldLines = db.StockMovementLines.Where(x => itemIds.Contains(x.ItemId))
                .Select(x => new { x.ItemId, x.Quantity, Type = x.StockMovement!.MovementType }).ToList();
            var balances = oldLines.GroupBy(x => x.ItemId).ToDictionary(g => g.Key,
                g => g.Sum(x => x.Type is "Opening" or "Receipt" or "Adjustment" or "QuarantineRelease"
                    ? x.Quantity : x.Type is "Issue" or "AdjustmentOut" ? -x.Quantity : 0m));
            foreach (var entry in requested)
            {
                var available = balances.GetValueOrDefault(entry.ItemId);
                if (entry.Quantity > available)
                    throw new InvalidOperationException($"Insufficient stock for {items[entry.ItemId].Code}. Available: {available:0.###}; requested: {entry.Quantity:0.###}.");
            }
        }
        var prefix = $"ST-{movementDate:yyyy}-";
        var last = db.StockMovements.Where(x => x.DocumentNumber.StartsWith(prefix))
            .Select(x => x.DocumentNumber).OrderByDescending(x => x).FirstOrDefault();
        var sequence = 1;
        if (last is not null && int.TryParse(last[prefix.Length..], out var parsed)) sequence = parsed + 1;
        var movement = new StockMovement
        {
            DocumentNumber = prefix + sequence.ToString("D6"), MovementType = type,
            MovementDate = movementDate.Date, Reference = Clean(reference), Notes = Clean(notes)
        };
        foreach (var entry in requested)
        {
            var item = items[entry.ItemId];
            movement.Lines.Add(new StockMovementLine
            {
                ItemId = item.Id, ItemCodeSnapshot = item.Code, ItemNameSnapshot = item.Name,
                UnitOfMeasureSnapshot = item.UnitOfMeasure, Quantity = entry.Quantity
            });
        }
        db.StockMovements.Add(movement);
        db.SaveChanges();
        transaction.Commit();
        return movement.DocumentNumber;
    }

    public decimal GetOnHand(int itemId)
    {
        using var db = CreateContext();
        var lines = db.StockMovementLines.Where(x => x.ItemId == itemId)
            .Select(x => new { x.Quantity, Type = x.StockMovement!.MovementType }).ToList();
        return lines.Sum(x => x.Type is "Opening" or "Receipt" or "Adjustment" or "QuarantineRelease"
            ? x.Quantity : x.Type is "Issue" or "AdjustmentOut" ? -x.Quantity : 0m);
    }

    public IReadOnlyList<StockMovement> GetLedger(int? itemId = null)
    {
        using var db = CreateContext();
        var query = db.StockMovements.AsNoTracking().Include(x => x.Lines).AsQueryable();
        if (itemId.HasValue) query = query.Where(x => x.Lines.Any(line => line.ItemId == itemId.Value));
        return query.OrderByDescending(x => x.MovementDate).ThenByDescending(x => x.Id).ToList();
    }

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}