using Microsoft.EntityFrameworkCore;
using UnitFlow360.Core.Entities;
using UnitFlow360.Infrastructure.Data;

namespace UnitFlow360.Infrastructure.Services;

public sealed class InventoryService
{
    public string PostMovement(string movementType, DateTime movementDate,
        IEnumerable<(int ItemId, decimal Quantity)> entries, string? reference = null, string? notes = null)
    {
        ArgumentNullException.ThrowIfNull(entries);
        var type = (movementType ?? string.Empty).Trim();
        if (type is not ("Opening" or "Receipt" or "Issue" or "Adjustment" or "AdjustmentOut"))
            throw new InvalidOperationException("Movement type must be Opening, Receipt, Issue, Adjustment or AdjustmentOut.");

        var requested = entries.ToList();
        if (requested.Count == 0)
            throw new InvalidOperationException("Add at least one stock line.");
        if (requested.Any(x => x.Quantity <= 0))
            throw new InvalidOperationException("Every stock quantity must be greater than zero.");

        using var db = DatabaseBootstrapper.CreateDbContext();
        using var transaction = db.Database.BeginTransaction();

        var prefix = $"ST-{movementDate:yyyy}-";
        var last = db.StockMovements.Where(x => x.DocumentNumber.StartsWith(prefix))
            .Select(x => x.DocumentNumber).OrderByDescending(x => x).FirstOrDefault();
        var sequence = 1;
        if (last is not null && int.TryParse(last[prefix.Length..], out var parsed)) sequence = parsed + 1;

        var movement = new StockMovement
        {
            DocumentNumber = prefix + sequence.ToString("D6"),
            MovementType = type,
            MovementDate = movementDate.Date,
            Reference = Clean(reference),
            Notes = Clean(notes)
        };

        foreach (var entry in requested)
        {
            var item = db.Items.SingleOrDefault(x => x.Id == entry.ItemId && x.IsActive)
                ?? throw new InvalidOperationException("A stock line refers to an inactive or missing item.");
            movement.Lines.Add(new StockMovementLine
            {
                ItemId = item.Id,
                ItemCodeSnapshot = item.Code,
                ItemNameSnapshot = item.Name,
                UnitOfMeasureSnapshot = item.UnitOfMeasure,
                Quantity = decimal.Round(entry.Quantity, 3)
            });
        }

        db.StockMovements.Add(movement);
        db.SaveChanges();
        transaction.Commit();
        return movement.DocumentNumber;
    }

    public decimal GetOnHand(int itemId)
    {
        using var db = DatabaseBootstrapper.CreateDbContext();
        var receipts = db.StockMovementLines
            .Where(x => x.ItemId == itemId && (x.StockMovement!.MovementType == "Opening"
                || x.StockMovement.MovementType == "Receipt"))
            .Sum(x => (decimal?)x.Quantity) ?? 0m;
        var issues = db.StockMovementLines
            .Where(x => x.ItemId == itemId && x.StockMovement!.MovementType == "Issue")
            .Sum(x => (decimal?)x.Quantity) ?? 0m;
        var adjustmentsIn = db.StockMovementLines
            .Where(x => x.ItemId == itemId && x.StockMovement!.MovementType == "Adjustment")
            .Sum(x => (decimal?)x.Quantity) ?? 0m;
        var adjustmentsOut = db.StockMovementLines
            .Where(x => x.ItemId == itemId && x.StockMovement!.MovementType == "AdjustmentOut")
            .Sum(x => (decimal?)x.Quantity) ?? 0m;
        return receipts - issues + adjustmentsIn - adjustmentsOut;
    }

    public IReadOnlyList<StockMovement> GetLedger(int? itemId = null)
    {
        using var db = DatabaseBootstrapper.CreateDbContext();
        var query = db.StockMovements.AsNoTracking().Include(x => x.Lines).AsQueryable();
        if (itemId.HasValue) query = query.Where(x => x.Lines.Any(line => line.ItemId == itemId.Value));
        return query.OrderByDescending(x => x.MovementDate).ThenByDescending(x => x.Id).ToList();
    }

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
