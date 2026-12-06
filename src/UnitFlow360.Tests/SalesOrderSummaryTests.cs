using UnitFlow360.Core.Entities;
using UnitFlow360.Infrastructure.Services;
using Xunit;

namespace UnitFlow360.Tests;

public sealed class SalesOrderSummaryTests
{
    [Fact]
    public void Summary_calculates_quantity_gross_discount_and_net_totals()
    {
        var order = new SalesOrder
        {
            OrderNumber = "SO-2026-000001", PartyCodeSnapshot = "C001", PartyNameSnapshot = "Test Customer",
            OrderDate = new DateTime(2026, 12, 1), Status = "Draft",
            Lines =
            {
                new SalesOrderLine { Quantity = 10m, UnitPrice = 20m, DiscountPercent = 10m },
                new SalesOrderLine { Quantity = 2.5m, UnitPrice = 40m, DiscountPercent = 0m }
            }
        };
        var summary = SalesOrderService.BuildSummary(order);
        Assert.Equal(2, summary.LineCount);
        Assert.Equal(12.5m, summary.TotalQuantity);
        Assert.Equal(300m, summary.GrossAmount);
        Assert.Equal(20m, summary.DiscountAmount);
        Assert.Equal(280m, summary.NetAmount);
    }

    [Fact]
    public void Confirmed_order_with_past_required_date_is_marked_overdue()
    {
        var order = new SalesOrder
        {
            OrderNumber = "SO-2026-000002", PartyCodeSnapshot = "C001", PartyNameSnapshot = "Test Customer",
            OrderDate = DateTime.Today.AddDays(-10), RequiredByDate = DateTime.Today.AddDays(-2), Status = "Confirmed"
        };
        var summary = SalesOrderService.BuildSummary(order);
        Assert.True(summary.IsOverdue);
        Assert.Equal(-2, summary.DaysToDue);
    }

    [Fact]
    public void Draft_order_is_not_marked_overdue()
    {
        var order = new SalesOrder
        {
            OrderNumber = "SO-2026-000003", PartyCodeSnapshot = "C001", PartyNameSnapshot = "Test Customer",
            OrderDate = DateTime.Today.AddDays(-10), RequiredByDate = DateTime.Today.AddDays(-2), Status = "Draft"
        };
        Assert.False(SalesOrderService.BuildSummary(order).IsOverdue);
    }
}