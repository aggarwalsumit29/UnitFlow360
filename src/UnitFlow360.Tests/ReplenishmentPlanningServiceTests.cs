using UnitFlow360.Infrastructure.Services;
using Xunit;

namespace UnitFlow360.Tests;

public sealed class ReplenishmentPlanningServiceTests
{
    [Theory]
    [InlineData(5, 0, 10, 30, 25)]
    [InlineData(5, 10, 10, 30, 15)]
    [InlineData(5, 25, 10, 30, 0)]
    [InlineData(10, 0, 10, 30, 20)]
    [InlineData(11, 0, 10, 30, 0)]
    [InlineData(5, 0, 10, 8, 5)]
    [InlineData(0, 0, 0, 30, 0)]
    public void Suggested_quantity_accounts_for_available_stock_open_orders_and_thresholds(
        decimal available, decimal openPo, decimal reorder, decimal target, decimal expected)
    {
        Assert.Equal(expected, ReplenishmentPlanningService.CalculateSuggestedQuantity(
            available, openPo, reorder, target));
    }

    [Fact]
    public void Suggested_quantity_rejects_negative_inputs()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            ReplenishmentPlanningService.CalculateSuggestedQuantity(1, -1, 2, 5));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            ReplenishmentPlanningService.CalculateSuggestedQuantity(1, 0, -2, 5));
    }
}
