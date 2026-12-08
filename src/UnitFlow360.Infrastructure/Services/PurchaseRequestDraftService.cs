using Microsoft.EntityFrameworkCore;
using UnitFlow360.Core.Entities;
using UnitFlow360.Infrastructure.Data;

namespace UnitFlow360.Infrastructure.Services;

public sealed class PurchaseRequestDraftService
{
    private readonly Func<UnitFlow360DbContext> _contextFactory;
    public PurchaseRequestDraftService() : this(DatabaseBootstrapper.CreateDbContext) { }
    public PurchaseRequestDraftService(Func<UnitFlow360DbContext> contextFactory)
        => _contextFactory = contextFactory ?? throw new ArgumentNullException(nameof(contextFactory));

    public void UpdateDraft(string requestNumber, DateTime requestDate, DateTime? requiredByDate,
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
        var request = db.PurchaseRequests.Include(x => x.Lines)
            .FirstOrDefault(x => x.RequestNumber == requestNumber)
            ?? throw new InvalidOperationException("Purchase request was not found.");
        if (request.Status != "Draft")
            throw new InvalidOperationException("Only draft purchase requests can be edited.");

        var ids = requested.Select(x => x.ItemId).ToList();
        var items = db.Items.Where(x => ids.Contains(x.Id) && x.IsActive).ToDictionary(x => x.Id);
        if (items.Count != ids.Count)
            throw new InvalidOperationException("A purchase request contains an inactive or missing item.");

        request.RequestDate = requestDate.Date;
        request.RequiredByDate = requiredByDate?.Date;
        request.Notes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim();
        request.UpdatedAtUtc = DateTime.UtcNow;
        db.PurchaseRequestLines.RemoveRange(request.Lines);
        request.Lines.Clear();
        foreach (var line in requested)
        {
            var item = items[line.ItemId];
            request.Lines.Add(new PurchaseRequestLine
            {
                ItemId = item.Id, ItemCodeSnapshot = item.Code, ItemNameSnapshot = item.Name,
                UnitOfMeasureSnapshot = item.UnitOfMeasure, RequestedQuantity = line.RequestedQuantity,
                Purpose = string.IsNullOrWhiteSpace(line.Purpose) ? null : line.Purpose.Trim()
            });
        }
        db.SaveChanges();
    }
}