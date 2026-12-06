using Microsoft.EntityFrameworkCore;
using UnitFlow360.Infrastructure.Data;

namespace UnitFlow360.Infrastructure.Services;

public sealed record DashboardMetricsRow(
    int ActiveItems, int OutOfStockItems, int ReorderItems,
    int ActiveCustomers, int ActiveSuppliers,
    int DraftOrders, int OpenOrders, int PartiallyDispatchedOrders,
    int OverdueOrders, int OrdersOlderThan15Days,
    int DispatchesThisMonth, decimal DispatchQuantityThisMonth);

public sealed record DashboardPendingOrderRow(
    string OrderNumber, DateTime OrderDate, string PartyCode, string PartyName,
    string Status, int PendingLines, int AgeDays, DateTime? RequiredByDate);

public sealed record DashboardPartyAgeingRow(
    string PartyCode, string PartyName, int OpenOrders, int PendingLines,
    DateTime OldestOrderDate, int OldestAgeDays);

public sealed class DashboardService
{
    public (DashboardMetricsRow Metrics, IReadOnlyList<DashboardPendingOrderRow> PendingOrders,
        IReadOnlyList<DashboardPartyAgeingRow> PartyAgeing) GetOverview()
    {
        using var db = DatabaseBootstrapper.CreateDbContext();
        var inventory = new InventoryService().GetBalances();
        var orders = db.SalesOrders.AsNoTracking().Include(x => x.Lines).ToList();
        var lineIds = orders.SelectMany(x => x.Lines).Select(x => x.Id).ToList();
        var dispatched = db.DispatchLines.AsNoTracking()
            .Where(x => lineIds.Contains(x.SalesOrderLineId))
            .GroupBy(x => x.SalesOrderLineId)
            .Select(g => new { LineId = g.Key, Quantity = g.Sum(y => y.Quantity) })
            .ToDictionary(x => x.LineId, x => x.Quantity);

        var today = DateTime.Today;
        var openOrders = orders.Where(x => x.Status is "Confirmed" or "PartiallyDispatched")
            .Select(order =>
            {
                var pendingLines = order.Lines.Count(line =>
                    line.Quantity - dispatched.GetValueOrDefault(line.Id) > 0);
                return new DashboardPendingOrderRow(order.OrderNumber, order.OrderDate,
                    order.PartyCodeSnapshot, order.PartyNameSnapshot, order.Status,
                    pendingLines, Math.Max(0, (today - order.OrderDate.Date).Days), order.RequiredByDate);
            })
            .Where(x => x.PendingLines > 0)
            .OrderByDescending(x => x.AgeDays).ThenBy(x => x.OrderDate).ToList();

        var partyAgeing = openOrders.GroupBy(x => new { x.PartyCode, x.PartyName })
            .Select(group =>
            {
                var oldest = group.OrderBy(x => x.OrderDate).First();
                return new DashboardPartyAgeingRow(group.Key.PartyCode, group.Key.PartyName,
                    group.Count(), group.Sum(x => x.PendingLines), oldest.OrderDate, oldest.AgeDays);
            })
            .OrderByDescending(x => x.OldestAgeDays).ThenBy(x => x.PartyName).ToList();

        var monthStart = new DateTime(today.Year, today.Month, 1);
        var dispatches = db.DispatchDocuments.AsNoTracking().Include(x => x.Lines)
            .Where(x => x.DispatchDate >= monthStart && x.DispatchDate < monthStart.AddMonths(1)).ToList();
        var metrics = new DashboardMetricsRow(
            inventory.Count,
            inventory.Count(x => x.Status == "Out of stock"),
            inventory.Count(x => x.Status == "Reorder"),
            db.Parties.AsNoTracking().Count(x => x.IsActive),
            db.Suppliers.AsNoTracking().Count(x => x.IsActive),
            orders.Count(x => x.Status == "Draft"),
            openOrders.Count,
            openOrders.Count(x => x.Status == "PartiallyDispatched"),
            openOrders.Count(x => x.RequiredByDate.HasValue && x.RequiredByDate.Value.Date < today),
            openOrders.Count(x => x.AgeDays >= 15),
            dispatches.Count,
            dispatches.SelectMany(x => x.Lines).Sum(x => x.Quantity));

        return (metrics, openOrders, partyAgeing);
    }
}
