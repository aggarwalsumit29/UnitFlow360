using UnitFlow360.Infrastructure.Services;
using Xunit;

namespace UnitFlow360.Tests;

public sealed class PackingSlipDataTests
{
    [Fact]
    public void Packing_slip_total_quantity_sums_all_packed_lines()
    {
        var data = new PackingSlipData("PK-2026-000001", new DateTime(2026, 12, 12),
            "SO-2026-000001", "C001", "Customer One", "Handle carefully",
            new[]
            {
                new PackingSlipLine("ITM-1", "Item One", "Nos", 8m),
                new PackingSlipLine("ITM-2", "Item Two", "Box", 2.75m)
            });

        Assert.Equal(10.75m, data.TotalQuantity);
    }

    [Fact]
    public void Empty_packing_slip_has_zero_total_quantity()
    {
        var data = new PackingSlipData("PK-2026-000002", new DateTime(2026, 12, 12),
            "SO-2026-000002", "C001", "Customer One", "",
            Array.Empty<PackingSlipLine>());

        Assert.Equal(0m, data.TotalQuantity);
    }
}
