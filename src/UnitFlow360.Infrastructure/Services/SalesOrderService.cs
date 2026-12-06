using Microsoft.EntityFrameworkCore;
using UnitFlow360.Core.Entities;
using UnitFlow360.Infrastructure.Data;

namespace UnitFlow360.Infrastructure.Services;

public sealed record SalesOrderSummaryRow(int Id, string OrderNumber, DateTime OrderDate, DateTime? RequiredByDate, string PartyCode, string PartyName, string Status, int LineCount, decimal TotalQuantity, decimal GrossAmount, decimal DiscountAmount, decimal NetAmount, bool IsOverdue, int DaysToDue);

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

        foreach (var requested in lines)
        {
            if (requested.Quantity <= 0)
                throw new InvalidOperationException("Every order quantity must be greater than zero.");
            if (requested.UnitPrice < 0)
                throw new InvalidOperationException("Unit price cannot be negative.");
            if (requested.DiscountPercent is < 0 or > 100)
                throw new InvalidOperationException("Line discount must be between 0 and 100 percent.");

            var item = db.Items.SingleOrDefault(x => x.Id == requested.ItemId && x.IsActive)
                ?? throw new InvalidOperationException("An order line refers to an inactive or missing item.");

            order.Lines.Add(new SalesOrderLine
            {
                ItemId = item.Id,
                ItemCodeSnapshot = item.Code,
                ItemNameSnapshot = item.Name,
                UnitOfMeasureSnapshot = item.UnitOfMeasure,
                Quantity = decimal.Round(requested.Quantity, 3),
                UnitPrice = decimal.Round(requested.UnitPrice, 2),
                DiscountPercent = decimal.Round(requested.DiscountPercent, 2)
            });
        }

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
        var order = db.SalesOrders.SingleOrDefault(x => x.OrderNumber == orderNumber.Trim())
            ?? throw new InvalidOperationException("Order not found.");

        if (order.Status != "Draft")
            throw new InvalidOperationException("Only draft orders can be confirmed.");

        if (!order.Lines.Any())
            throw new InvalidOperationException("An order must contain at least one item.");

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
        var overdue = order.Status == "Confirmed" && due.HasValue && due.Value < today;
        var daysToDue = due.HasValue ? (due.Value - today).Days : 0;
        return new SalesOrderSummaryRow(order.Id, order.OrderNumber, order.OrderDate, order.RequiredByDate,
            order.PartyCodeSnapshot, order.PartyNameSnapshot, order.Status, lines.Count, lines.Sum(x => x.Quantity),
            decimal.Round(gross, 2), decimal.Round(discount, 2), decimal.Round(gross - discount, 2), overdue, daysToDue);
    }

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}