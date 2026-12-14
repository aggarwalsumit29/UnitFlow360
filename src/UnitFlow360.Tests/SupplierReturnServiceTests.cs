using UnitFlow360.Infrastructure.Services;
using Xunit;

namespace UnitFlow360.Tests;

public sealed class SupplierReturnServiceTests
{
    [Theory]
    [InlineData(10, 0, 10)]
    [InlineData(10, 4, 6)]
    [InlineData(10, 10, 0)]
    [InlineData(0, 0, 0)]
    public void Pending_return_is_accepted_less_prior_returns(decimal accepted, decimal returned, decimal expected)
        => Assert.Equal(expected, SupplierReturnService.CalculatePendingReturn(accepted, returned));

    [Theory]
    [InlineData(10, 0, 10)]
    [InlineData(10, 4, 6)]
    [InlineData(10, 10, 0)]
    public void Pending_replacement_is_returned_less_received(decimal returned, decimal received, decimal expected)
        => Assert.Equal(expected, SupplierReturnService.CalculatePendingReplacement(returned, received));

    [Fact]
    public void Pending_return_rejects_over_return()
        => Assert.Throws<ArgumentOutOfRangeException>(() => SupplierReturnService.CalculatePendingReturn(5, 6));

    [Fact]
    public void Pending_replacement_rejects_over_receipt()
        => Assert.Throws<ArgumentOutOfRangeException>(() => SupplierReturnService.CalculatePendingReplacement(5, 6));
}
