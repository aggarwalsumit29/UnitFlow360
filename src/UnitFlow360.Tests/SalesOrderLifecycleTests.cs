using UnitFlow360.Core.Entities;
using UnitFlow360.Infrastructure.Services;
using Xunit;

namespace UnitFlow360.Tests;

public sealed class SalesOrderLifecycleTests
{
    [Theory]
    [InlineData("Confirmed", false, true)]
    [InlineData("Confirmed", true, false)]
    [InlineData("PartiallyDispatched", false, false)]
    [InlineData("Dispatched", false, false)]
    [InlineData("Draft", false, false)]
    [InlineData("Cancelled", false, false)]
    public void Only_confirmed_orders_without_dispatch_history_can_be_amended(
        string status, bool hasDispatches, bool expected)
    {
        Assert.Equal(expected, SalesOrderService.IsConfirmedOrderAmendable(status, hasDispatches));
    }

    [Theory]
    [InlineData(7, 7, true)]
    [InlineData(7, 8, false)]
    public void Confirmed_order_amendment_must_keep_the_original_customer(int originalPartyId, int requestedPartyId, bool expected)
    {
        Assert.Equal(expected, SalesOrderService.IsSamePartyForAmendment(originalPartyId, requestedPartyId));
    }

    [Fact]
    public void Summary_calculates_gross_discount_net_and_quantity()
    {
        var order = new SalesOrder { OrderNumber = "SO-1", PartyCodeSnapshot = "C1", PartyNameSnapshot = "Customer",
            OrderDate = DateTime.Today, Status = "Draft", Lines = {
                new SalesOrderLine { Quantity = 10m, UnitPrice = 20m, DiscountPercent = 10m },
                new SalesOrderLine { Quantity = 2.5m, UnitPrice = 40m, DiscountPercent = 0m } } };
        var row = SalesOrderService.BuildSummary(order);
        Assert.Equal(12.5m, row.TotalQuantity);
        Assert.Equal(300m, row.GrossAmount);
        Assert.Equal(20m, row.DiscountAmount);
        Assert.Equal(280m, row.NetAmount);
        Assert.Equal(2, row.LineCount);
    }

    [Fact]
    public void Draft_order_is_not_overdue_even_if_required_date_has_passed()
    {
        var order = new SalesOrder { OrderNumber = "SO-2", PartyCodeSnapshot = "C1", PartyNameSnapshot = "Customer",
            OrderDate = DateTime.Today.AddDays(-5), RequiredByDate = DateTime.Today.AddDays(-1), Status = "Draft" };
        Assert.False(SalesOrderService.BuildSummary(order).IsOverdue);
    }

    [Fact]
    public void Partially_dispatched_order_with_past_required_date_is_overdue()
    {
        var order = new SalesOrder { OrderNumber = "SO-4", PartyCodeSnapshot = "C1", PartyNameSnapshot = "Customer",
            OrderDate = DateTime.Today.AddDays(-20), RequiredByDate = DateTime.Today.AddDays(-2), Status = "PartiallyDispatched" };
        var row = SalesOrderService.BuildSummary(order);
        Assert.True(row.IsOverdue);
        Assert.Equal(-2, row.DaysToDue);
    }

    [Fact]
    public void Confirmed_order_with_past_required_date_is_overdue()
    {
        var order = new SalesOrder { OrderNumber = "SO-3", PartyCodeSnapshot = "C1", PartyNameSnapshot = "Customer",
            OrderDate = DateTime.Today.AddDays(-5), RequiredByDate = DateTime.Today.AddDays(-1), Status = "Confirmed" };
        var row = SalesOrderService.BuildSummary(order);
        Assert.True(row.IsOverdue);
        Assert.Equal(-1, row.DaysToDue);
    }

    [Fact]
    public void Pending_item_demand_rolls_up_open_orders_and_excludes_fully_fulfilled_items()
    {
        var order1 = new SalesOrder { OrderNumber = "SO-1", Status = "PartiallyDispatched", Lines = {
            new SalesOrderLine { Id = 11, ItemId = 5, ItemCodeSnapshot = "IT-5", ItemNameSnapshot = "Widget", UnitOfMeasureSnapshot = "Nos", Quantity = 10m },
            new SalesOrderLine { Id = 12, ItemId = 8, ItemCodeSnapshot = "IT-8", ItemNameSnapshot = "Bolt", UnitOfMeasureSnapshot = "Nos", Quantity = 4m } } };
        var order2 = new SalesOrder { OrderNumber = "SO-2", Status = "Confirmed", Lines = {
            new SalesOrderLine { Id = 21, ItemId = 5, ItemCodeSnapshot = "IT-5", ItemNameSnapshot = "Widget", UnitOfMeasureSnapshot = "Nos", Quantity = 15m } } };
        var rows = SalesOrderService.BuildPendingItemDemand(new[] { order1, order2 },
            new Dictionary<int, decimal> { [11] = 6m, [12] = 4m, [21] = 0m });

        var widget = Assert.Single(rows, x => x.ItemId == 5);
        Assert.Equal(25m, widget.OrderedQuantity);
        Assert.Equal(6m, widget.DispatchedQuantity);
        Assert.Equal(19m, widget.PendingQuantity);
        Assert.Equal(2, widget.OpenOrderCount);
        Assert.DoesNotContain(rows, x => x.ItemId == 8);
    }

    [Fact]
    public void Pending_item_demand_keeps_different_historical_units_separate()
    {
        var order = new SalesOrder { OrderNumber = "SO-UNIT", Status = "Confirmed", Lines = {
            new SalesOrderLine { Id = 41, ItemId = 9, ItemCodeSnapshot = "IT-9", ItemNameSnapshot = "Material", UnitOfMeasureSnapshot = "Kg", Quantity = 12m },
            new SalesOrderLine { Id = 42, ItemId = 9, ItemCodeSnapshot = "IT-9", ItemNameSnapshot = "Material", UnitOfMeasureSnapshot = "Nos", Quantity = 5m } } };

        var rows = SalesOrderService.BuildPendingItemDemand(new[] { order }, new Dictionary<int, decimal>());

        Assert.Equal(2, rows.Count);
        Assert.Equal(12m, Assert.Single(rows, x => x.Unit == "Kg").PendingQuantity);
        Assert.Equal(5m, Assert.Single(rows, x => x.Unit == "Nos").PendingQuantity);
    }

    [Fact]
    public void Pending_order_ageing_uses_inclusive_15_day_cutoff_and_remaining_quantity()
    {
        var today = new DateTime(2026, 12, 7);
        var aged = new SalesOrder { OrderNumber = "SO-AGED", OrderDate = today.AddDays(-15),
            PartyCodeSnapshot = "C1", PartyNameSnapshot = "Customer", Status = "PartiallyDispatched", Lines = {
                new SalesOrderLine { Id = 51, Quantity = 10m } } };
        var recent = new SalesOrder { OrderNumber = "SO-RECENT", OrderDate = today.AddDays(-14),
            Status = "Confirmed", Lines = { new SalesOrderLine { Id = 52, Quantity = 4m } } };
        var completed = new SalesOrder { OrderNumber = "SO-DONE", OrderDate = today.AddDays(-30),
            Status = "Dispatched", Lines = { new SalesOrderLine { Id = 53, Quantity = 8m } } };

        var rows = SalesOrderService.BuildPendingOrderAgeing(
            new[] { aged, recent, completed },
            new Dictionary<int, decimal> { [51] = 6m }, today);

        var row = Assert.Single(rows);
        Assert.Equal("SO-AGED", row.OrderNumber);
        Assert.Equal(15, row.AgeDays);
        Assert.Equal(6m, row.DispatchedQuantity);
        Assert.Equal(4m, row.PendingQuantity);
    }

    [Fact]
    public void Pending_order_ageing_rejects_negative_age_threshold()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            SalesOrderService.BuildPendingOrderAgeing(
                Array.Empty<SalesOrder>(), new Dictionary<int, decimal>(), DateTime.Today, -1));
    }

    [Fact]
    public void Stock_requirement_subtracts_available_stock_and_excludes_fully_covered_items()
    {
        var demand = new[]
        {
            new PendingItemDemandRow(1, "A", "Item A", "Nos", 20m, 5m, 15m, 2),
            new PendingItemDemandRow(2, "B", "Item B", "Kg", 8m, 0m, 8m, 1),
            new PendingItemDemandRow(3, "C", "Item C", "Nos", 4m, 4m, 0m, 1)
        };

        var rows = SalesOrderService.BuildStockRequirement(demand,
            new Dictionary<int, decimal> { [1] = 6m, [2] = 0m, [3] = 20m });

        Assert.Equal(2, rows.Count);
        var itemA = Assert.Single(rows, x => x.ItemId == 1);
        Assert.Equal(15m, itemA.PendingDemand);
        Assert.Equal(6m, itemA.AvailableStock);
        Assert.Equal(9m, itemA.ShortageQuantity);
        var itemB = Assert.Single(rows, x => x.ItemId == 2);
        Assert.Equal(8m, itemB.ShortageQuantity);
    }

    [Fact]
    public void Stock_requirement_does_not_treat_negative_available_stock_as_supply()
    {
        var demand = new[] { new PendingItemDemandRow(1, "A", "Item A", "Nos", 5m, 0m, 5m, 1) };
        var row = Assert.Single(SalesOrderService.BuildStockRequirement(demand,
            new Dictionary<int, decimal> { [1] = -3m }));
        Assert.Equal(0m, row.AvailableStock);
        Assert.Equal(5m, row.ShortageQuantity);
    }

    [Fact]
    public void Pending_item_demand_search_matches_item_code_or_name()
    {
        var order = new SalesOrder { OrderNumber = "SO-3", Status = "Confirmed", Lines = {
            new SalesOrderLine { Id = 31, ItemId = 5, ItemCodeSnapshot = "IT-5", ItemNameSnapshot = "Widget", UnitOfMeasureSnapshot = "Nos", Quantity = 3m } } };
        var rows = SalesOrderService.BuildPendingItemDemand(new[] { order }, new Dictionary<int, decimal>(), "widget");
        Assert.Single(rows);
        Assert.Equal(3m, rows[0].PendingQuantity);
    }

}