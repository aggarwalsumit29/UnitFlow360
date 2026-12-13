using UnitFlow360.Infrastructure.Services;
using Xunit;

namespace UnitFlow360.Tests;

public sealed class StockMovementReportServiceTests
{
    [Fact]
    public void Date_range_accepts_same_day_and_open_ended_ranges()
    {
        var date = new DateTime(2026, 12, 12);
        StockMovementReportService.ValidateDateRange(date, date);
        StockMovementReportService.ValidateDateRange(date, null);
        StockMovementReportService.ValidateDateRange(null, date);
    }

    [Fact]
    public void Date_range_rejects_start_after_end()
    {
        var error = Assert.Throws<InvalidOperationException>(() =>
            StockMovementReportService.ValidateDateRange(
                new DateTime(2026, 12, 13), new DateTime(2026, 12, 12)));
        Assert.Equal("From date cannot be later than To date.", error.Message);
    }

    [Fact]
    public void Csv_export_preserves_report_columns_and_formats_quantities()
    {
        var rows = new[]
        {
            new StockMovementReportRow(new DateTime(2026, 12, 12), "ST-2026-000001",
                "Receipt", "RM-01", "Raw Material, Grade A", "Kg", 12.5m, "GRN-01", "Checked")
        };

        var csv = StockMovementReportService.ToCsv(rows);

        Assert.Contains("Date,Document No.,Movement Type,Item Code,Item Name,Unit,Quantity,Reference,Notes", csv);
        Assert.Contains("2026-12-12,ST-2026-000001,Receipt,RM-01,\"Raw Material, Grade A\",Kg,12.5,GRN-01,Checked", csv);
    }
}
