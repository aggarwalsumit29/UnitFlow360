using UnitFlow360.Infrastructure.Services;
using Xunit;

namespace UnitFlow360.Tests;

public sealed class CsvExportServiceTests
{
    [Fact]
    public void Csv_export_writes_headers_rows_and_crlf_line_endings()
    {
        var csv = CsvExportService.ToCsv(
            new[] { "Item Code", "Quantity" },
            new[] { new string?[] { "RM001", "12.5" } });

        Assert.Equal("Item Code,Quantity\r\nRM001,12.5\r\n", csv);
    }

    [Fact]
    public void Csv_export_escapes_commas_quotes_and_line_breaks()
    {
        var csv = CsvExportService.ToCsv(
            new[] { "Name", "Notes" },
            new[] { new string?[] { "Steel, Rod", "Said \"use, carefully\"\r\nchecked" } });

        Assert.Equal("Name,Notes\r\n\"Steel, Rod\",\"Said \"\"use, carefully\"\"\r\nchecked\"\r\n", csv);
    }

    [Fact]
    public void Csv_export_handles_null_values_as_empty_cells()
    {
        var csv = CsvExportService.ToCsv(new[] { "Code", "Notes" },
            new[] { new string?[] { "RM001", null } });

        Assert.Equal("Code,Notes\r\nRM001,\r\n", csv);
    }
}
