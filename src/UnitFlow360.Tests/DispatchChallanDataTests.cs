using UnitFlow360.Infrastructure.Services;
using Xunit;

namespace UnitFlow360.Tests;

public sealed class DispatchChallanDataTests
{
    [Fact]
    public void Challan_total_quantity_sums_all_document_lines()
    {
        var data = new DispatchChallanData("DSP-2026-000001", new DateTime(2026, 12, 12),
            "C001", "Customer One", "Transport Co", "PB08AB1234", "LR-123", "",
            "SO-2026-000001, SO-2026-000002",
            new[]
            {
                new DispatchChallanLine("ITM-1", "Item One", "Nos", 12.5m),
                new DispatchChallanLine("ITM-2", "Item Two", "Box", 3m)
            });

        Assert.Equal(15.5m, data.TotalQuantity);
    }

    [Fact]
    public void Empty_challan_has_zero_total_quantity()
    {
        var data = new DispatchChallanData("DSP-2026-000002", new DateTime(2026, 12, 12),
            "C001", "Customer One", "", "", "", "", "", Array.Empty<DispatchChallanLine>());

        Assert.Equal(0m, data.TotalQuantity);
    }
}
