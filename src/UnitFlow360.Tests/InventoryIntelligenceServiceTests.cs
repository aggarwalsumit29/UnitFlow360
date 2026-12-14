using UnitFlow360.Infrastructure.Services;
using Xunit;

namespace UnitFlow360.Tests;

public sealed class InventoryIntelligenceServiceTests
{
    [Theory]
    [InlineData(0, "Moving")]
    [InlineData(29, "Moving")]
    [InlineData(30, "Slow-moving")]
    [InlineData(89, "Slow-moving")]
    [InlineData(90, "Non-moving")]
    [InlineData(365, "Non-moving")]
    [InlineData(null, "Non-moving")]
    public void Movement_age_uses_inclusive_threshold_boundaries(int? days, string expected)
    {
        Assert.Equal(expected, InventoryIntelligenceService.ClassifyMovementAge(days));
    }

    [Fact]
    public void Movement_age_rejects_invalid_thresholds()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            InventoryIntelligenceService.ClassifyMovementAge(30, 0, 90));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            InventoryIntelligenceService.ClassifyMovementAge(30, 30, 30));
    }
}
