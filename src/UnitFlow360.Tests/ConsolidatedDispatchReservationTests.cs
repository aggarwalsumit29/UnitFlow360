using UnitFlow360.Infrastructure.Services;
using Xunit;

namespace UnitFlow360.Tests;

public sealed class ConsolidatedDispatchReservationTests
{
    [Theory]
    [InlineData(100, 60, 40, true)]
    [InlineData(100, 60, 41, false)]
    [InlineData(100, 100, 1, false)]
    [InlineData(100, 0, 100, true)]
    [InlineData(100, 0, 101, false)]
    public void DispatchMustNotConsumeStockReservedForOtherOrders(
        decimal onHand, decimal reservedForOtherOrders, decimal dispatchQuantity, bool expected)
    {
        Assert.Equal(expected, DispatchService.CanDispatchAgainstOtherReservations(
            onHand, reservedForOtherOrders, dispatchQuantity));
    }
}
