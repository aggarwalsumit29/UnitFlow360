using Microsoft.EntityFrameworkCore;
using UnitFlow360.Infrastructure.Data;

namespace UnitFlow360.Infrastructure.Services;

public sealed record StockMovementReportRow(
    DateTime MovementDate, string DocumentNumber, string MovementType,
    string ItemCode, string ItemName, string Unit, decimal Quantity,
    string? Reference, string? Notes);

public sealed class StockMovementReportService
{
    private readonly Func<UnitFlow360DbContext> _contextFactory;

    public StockMovementReportService() : this(DatabaseBootstrapper.CreateDbContext) { }

    public StockMovementReportService(Func<UnitFlow360DbContext> contextFactory)
        => _contextFactory = contextFactory ?? throw new ArgumentNullException(nameof(contextFactory));

    public static void ValidateDateRange(DateTime? fromDate, DateTime? toDate)
    {
        if (fromDate.HasValue && toDate.HasValue && fromDate.Value.Date > toDate.Value.Date)
            throw new InvalidOperationException("From date cannot be later than To date.");
    }

    public IReadOnlyList<StockMovementReportRow> GetReport(
        DateTime? fromDate = null, DateTime? toDate = null,
        string? search = null, string movementType = "All")
    {
        ValidateDateRange(fromDate, toDate);
        using var db = _contextFactory();
        var query = db.StockMovementLines.AsNoTracking()
            .Include(x => x.StockMovement).AsQueryable();

        if (fromDate.HasValue)
            query = query.Where(x => x.StockMovement!.MovementDate >= fromDate.Value.Date);
        if (toDate.HasValue)
        {
            var exclusiveEnd = toDate.Value.Date.AddDays(1);
            query = query.Where(x => x.StockMovement!.MovementDate < exclusiveEnd);
        }
        if (!string.IsNullOrWhiteSpace(movementType)
            && !string.Equals(movementType, "All", StringComparison.OrdinalIgnoreCase))
            query = query.Where(x => x.StockMovement!.MovementType == movementType.Trim());

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLowerInvariant();
            query = query.Where(x =>
                x.ItemCodeSnapshot.ToLower().Contains(term)
                || x.ItemNameSnapshot.ToLower().Contains(term)
                || x.StockMovement!.DocumentNumber.ToLower().Contains(term)
                || (x.StockMovement.Reference != null && x.StockMovement.Reference.ToLower().Contains(term))
                || (x.StockMovement.Notes != null && x.StockMovement.Notes.ToLower().Contains(term)));
        }

        return query.OrderBy(x => x.StockMovement!.MovementDate)
            .ThenBy(x => x.StockMovement!.DocumentNumber).ThenBy(x => x.ItemCodeSnapshot)
            .Select(x => new StockMovementReportRow(
                x.StockMovement!.MovementDate, x.StockMovement.DocumentNumber,
                x.StockMovement.MovementType, x.ItemCodeSnapshot, x.ItemNameSnapshot,
                x.UnitOfMeasureSnapshot, x.Quantity, x.StockMovement.Reference, x.StockMovement.Notes))
            .ToList();
    }

    public static string ToCsv(IEnumerable<StockMovementReportRow> rows)
    {
        ArgumentNullException.ThrowIfNull(rows);
        return CsvExportService.ToCsv(
            new[] { "Date", "Document No.", "Movement Type", "Item Code", "Item Name",
                "Unit", "Quantity", "Reference", "Notes" },
            rows.Select(x => new string?[]
            {
                x.MovementDate.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture),
                x.DocumentNumber, x.MovementType, x.ItemCode, x.ItemName, x.Unit,
                x.Quantity.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture),
                x.Reference, x.Notes
            }));
    }
}
