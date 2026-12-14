using UnitFlow360.Infrastructure.Services;
using Xunit;

namespace UnitFlow360.Tests;

public sealed class ProductionExecutionServiceTests
{
    [Theory]
    [InlineData(10, 3, 7)]
    [InlineData(5.5, 0.5, 5)]
    [InlineData(0, 0, 0)]
    public void Net_issued_quantity_subtracts_previous_material_returns(
        decimal grossIssued, decimal returned, decimal expected)
    {
        Assert.Equal(expected, ProductionExecutionService.CalculateNetIssuedQuantity(grossIssued, returned));
    }

    [Fact]
    public void Net_issued_quantity_rejects_returns_above_issued_quantity()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            ProductionExecutionService.CalculateNetIssuedQuantity(5, 5.001m));
    }

    [Fact]
    public void Production_close_out_requires_full_output_and_material_support()
    {
        ProductionExecutionService.ValidateProductionCloseOut(10, 10, 10);
        Assert.Throws<InvalidOperationException>(() =>
            ProductionExecutionService.ValidateProductionCloseOut(10, 9, 10));
        Assert.Throws<InvalidOperationException>(() =>
            ProductionExecutionService.ValidateProductionCloseOut(10, 10, 9.999m));
    }

    [Fact]
    public void Production_close_out_rejects_invalid_quantities()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            ProductionExecutionService.ValidateProductionCloseOut(0, 0, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            ProductionExecutionService.ValidateProductionCloseOut(10, -1, 10));
    }

    [Fact]
    public void Maximum_producible_quantity_uses_limiting_component()
    {
        var result = ProductionExecutionService.CalculateMaximumProducibleQuantity(100,
            new[]
            {
                (IssuedQuantity: 200m, QuantityPer: 2m, ScrapPercent: 0m),
                (IssuedQuantity: 75m, QuantityPer: 1m, ScrapPercent: 0m)
            });
        Assert.Equal(75m, result);
    }

    [Fact]
    public void Maximum_producible_quantity_applies_scrap_allowance()
    {
        var result = ProductionExecutionService.CalculateMaximumProducibleQuantity(100,
            new[]
            {
                (IssuedQuantity: 105m, QuantityPer: 1m, ScrapPercent: 5m)
            });
        Assert.Equal(100m, result);
    }

    [Fact]
    public void Maximum_producible_quantity_rounds_down_to_three_decimals()
    {
        var result = ProductionExecutionService.CalculateMaximumProducibleQuantity(100,
            new[]
            {
                (IssuedQuantity: 10m, QuantityPer: 3m, ScrapPercent: 0m)
            });
        Assert.Equal(3.333m, result);
    }

    [Fact]
    public void Maximum_producible_quantity_never_exceeds_order_quantity()
    {
        var result = ProductionExecutionService.CalculateMaximumProducibleQuantity(5,
            new[]
            {
                (IssuedQuantity: 100m, QuantityPer: 1m, ScrapPercent: 0m)
            });
        Assert.Equal(5m, result);
    }

    [Fact]
    public void Maximum_producible_quantity_rejects_invalid_inputs()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            ProductionExecutionService.CalculateMaximumProducibleQuantity(0,
                new[] { (1m, 1m, 0m) }));
        Assert.Throws<ArgumentException>(() =>
            ProductionExecutionService.CalculateMaximumProducibleQuantity(1,
                Array.Empty<(decimal, decimal, decimal)>()));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            ProductionExecutionService.CalculateMaximumProducibleQuantity(1,
                new[] { (-1m, 1m, 0m) }));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            ProductionExecutionService.CalculateMaximumProducibleQuantity(1,
                new[] { (1m, 0m, 0m) }));
    }
}