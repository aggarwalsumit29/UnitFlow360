using UnitFlow360.Infrastructure.Services;
using Xunit;

namespace UnitFlow360.Tests;

public sealed class SalesOrderCancellationTests
{
    [Fact]
    public void Cancellation_reason_is_required()
    {
        Assert.Throws<InvalidOperationException>(() => SalesOrderService.NormalizeCancellationReason(null));
        Assert.Throws<InvalidOperationException>(() => SalesOrderService.NormalizeCancellationReason("   "));
    }

    [Fact]
    public void Cancellation_reason_is_trimmed_before_saving()
    {
        Assert.Equal("Customer requested cancellation",
            SalesOrderService.NormalizeCancellationReason("  Customer requested cancellation  "));
    }

    [Fact]
    public void Cancellation_reason_has_a_300_character_limit()
    {
        Assert.Throws<InvalidOperationException>(() =>
            SalesOrderService.NormalizeCancellationReason(new string('x', 301)));
        Assert.Equal(300, SalesOrderService.NormalizeCancellationReason(new string('x', 300)).Length);
    }
}