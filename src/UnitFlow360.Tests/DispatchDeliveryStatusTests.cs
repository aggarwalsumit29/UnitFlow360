using UnitFlow360.Infrastructure.Services;
using Xunit;

namespace UnitFlow360.Tests;

public sealed class DispatchDeliveryStatusTests
{
    [Theory]
    [InlineData("Posted", "In Transit", true)]
    [InlineData("In Transit", "Delivered", true)]
    [InlineData("In Transit", "Delivery Failed", true)]
    [InlineData("Delivery Failed", "In Transit", true)]
    [InlineData("Delivery Failed", "Delivered", true)]
    [InlineData("Delivered", "In Transit", false)]
    [InlineData("Delivered", "Delivery Failed", false)]
    [InlineData("Posted", "Delivered", false)]
    [InlineData("Posted", "Delivery Failed", false)]
    [InlineData("Unknown", "Delivered", false)]
    public void Delivery_status_transition_rules_are_enforced(string current, string next, bool expected)
    {
        Assert.Equal(expected, DispatchService.IsValidDeliveryStatusTransition(current, next));
    }
}
