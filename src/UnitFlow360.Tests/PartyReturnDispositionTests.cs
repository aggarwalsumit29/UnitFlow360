using UnitFlow360.Infrastructure.Services;
using Xunit;

namespace UnitFlow360.Tests;

public sealed class PartyReturnDispositionTests
{
    [Theory]
    [InlineData("Restock", true)]
    [InlineData("Quarantine", true)]
    [InlineData("Repair", true)]
    [InlineData("Reject", true)]
    [InlineData("Scrap", true)]
    [InlineData("restock", false)]
    [InlineData("Unknown", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void Return_disposition_must_be_one_of_the_supported_inspection_outcomes(
        string? disposition, bool expected)
    {
        Assert.Equal(expected, PartyMaterialReturnService.IsValidDisposition(disposition));
    }
}
