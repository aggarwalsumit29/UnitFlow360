using UnitFlow360.Infrastructure.Services;
using Xunit;

namespace UnitFlow360.Tests;

public sealed class DispatchRequestValidationTests
{
    [Fact]
    public void Dispatch_request_accepts_valid_fractional_quantities()
    {
        var result = DispatchService.ValidateDispatchRequests(new[]
        {
            new DispatchLineRequest(10, 1.125m),
            new DispatchLineRequest(11, 2m)
        });

        Assert.Equal(2, result.Count);
        Assert.Equal(1.125m, result[0].Quantity);
    }

    [Fact]
    public void Dispatch_request_rejects_empty_selection()
    {
        Assert.Throws<InvalidOperationException>(() =>
            DispatchService.ValidateDispatchRequests(Array.Empty<DispatchLineRequest>()));
    }

    [Theory]
    [InlineData("0")]
    [InlineData("-1")]
    [InlineData("1.0001")]
    public void Dispatch_request_rejects_nonpositive_or_overprecision_quantity(string quantityText)
    {
        var quantity = decimal.Parse(quantityText, System.Globalization.CultureInfo.InvariantCulture);

        Assert.Throws<InvalidOperationException>(() =>
            DispatchService.ValidateDispatchRequests(new[] { new DispatchLineRequest(10, quantity) }));
    }

    [Fact]
    public void Dispatch_request_rejects_duplicate_order_lines()
    {
        Assert.Throws<InvalidOperationException>(() =>
            DispatchService.ValidateDispatchRequests(new[]
            {
                new DispatchLineRequest(10, 1m),
                new DispatchLineRequest(10, 2m)
            }));
    }

    [Fact]
    public void Dispatch_request_rejects_null_input()
    {
        Assert.Throws<ArgumentNullException>(() =>
            DispatchService.ValidateDispatchRequests(null!));
    }
}
