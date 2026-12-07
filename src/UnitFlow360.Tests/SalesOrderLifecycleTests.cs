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
}