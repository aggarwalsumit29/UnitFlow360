using UnitFlow360.Infrastructure.Services;
using Xunit;

namespace UnitFlow360.Tests;

public sealed class ProductionPlanningServiceTests
{
    [Theory]
    [InlineData(10, 2, 0, 20)]
    [InlineData(10, 2, 5, 21)]
    [InlineData(25, 0.5, 10, 13.75)]
    [InlineData(1, 1, 100, 2)]
    [InlineData(1.234, 2.5, 0, 3.085)]
    public void Required_quantity_applies_component_usage_and_scrap(
        decimal planned, decimal perUnit, decimal scrap, decimal expected)
    {
        Assert.Equal(expected, ProductionPlanningService.CalculateRequiredQuantity(planned, perUnit, scrap));
    }

    [Fact]
    public void Required_quantity_rejects_non_positive_quantities()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            ProductionPlanningService.CalculateRequiredQuantity(0, 1, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            ProductionPlanningService.CalculateRequiredQuantity(1, 0, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            ProductionPlanningService.CalculateRequiredQuantity(1, 1, -0.01m));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            ProductionPlanningService.CalculateRequiredQuantity(1, 1, 100.01m));
    }

    [Fact]
    public void Required_quantity_rounds_to_three_decimal_places_away_from_zero()
    {
        Assert.Equal(1.235m, ProductionPlanningService.CalculateRequiredQuantity(1, 1.2345m, 0));
    }
}