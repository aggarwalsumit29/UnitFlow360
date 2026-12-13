using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Reflection;
using Microsoft.Win32;
using UnitFlow360.Infrastructure.Services;

namespace UnitFlow360.App;

internal sealed record CustomerAnalysisRow(string CustomerCode, string Customer, int OrderCount, decimal OrderedQuantity, decimal GrossAmount, decimal DiscountAmount, decimal NetOrderValue, decimal OutstandingQuantity);
internal sealed record SupplierAnalysisRow(string SupplierCode, string Supplier, int PurchaseOrderCount, decimal OrderedQuantity, decimal AcceptedQuantity, decimal PendingQuantity, decimal RecordedOrderValue);
internal sealed record MonthlyOperationsRow(string Month, int CustomerOrders, decimal CustomerOrderValue, int PurchaseOrders, decimal PurchaseOrderValue, int GoodsReceipts, decimal AcceptedReceiptQuantity, int Dispatches, decimal DispatchedQuantity);

public partial class ReportsCentreWindow : Window
{
    private readonly StockMovementReportService _stock = new();
    private readonly SalesOrderService _sales = new();
    private readonly ProcurementService _procurement = new();
    private readonly DispatchService _dispatch = new();
    private readonly InventoryIntelligenceService _inventoryIntelligence = new();

    public ReportsCentreWindow()
    {
        InitializeComponent();
        LoadReports();
    }

    private (DateTime? From, DateTime? To) SelectedRange()
    {
        var from = FromDateBox.SelectedDate?.Date;
        var to = ToDateBox.SelectedDate?.Date;
        StockMovementReportService.ValidateDateRange(from, to);
        return (from, to);
    }

    private void LoadReports()
    {
        try
        {
            var (from, to) = SelectedRange();
            var stock = _stock.GetReport(from, to);
            StockGrid.ItemsSource = stock;
            StockSummaryText.Text = $"{stock.Count:N0} movement line(s)    Total movement quantity: {stock.Sum(x => x.Quantity):N3}";

            var sales = _sales.GetOrderSummaries(fromDate: from, toDate: to);
            SalesGrid.ItemsSource = sales;
            SalesSummaryText.Text = $"{sales.Count:N0} order(s)    Order value: {sales.Sum(x => x.NetAmount):N2}";

            var pending = _sales.GetPendingOrdersAtLeastDaysOld(0)
                .Where(x => (!from.HasValue || x.OrderDate.Date >= from.Value)
                    && (!to.HasValue || x.OrderDate.Date <= to.Value)).ToList();
            PendingGrid.ItemsSource = pending;
            PendingSummaryText.Text = $"{pending.Count:N0} pending order(s)    Outstanding quantity: {pending.Sum(x => x.PendingQuantity):N3}";

            var purchases = _procurement.GetPurchaseOrders()
                .Where(x => (!from.HasValue || x.OrderDate.Date >= from.Value)
                    && (!to.HasValue || x.OrderDate.Date <= to.Value)).ToList();
            PurchaseGrid.ItemsSource = purchases;
            PurchaseSummaryText.Text = $"{purchases.Count:N0} purchase order(s)    Order value: {purchases.Sum(x => x.OrderedLinesValue):N2}";

            var receipts = _procurement.GetGoodsReceipts()
                .Where(x => (!from.HasValue || x.ReceiptDate.Date >= from.Value)
                    && (!to.HasValue || x.ReceiptDate.Date <= to.Value)).ToList();
            ReceiptGrid.ItemsSource = receipts;
            ReceiptSummaryText.Text = $"{receipts.Count:N0} goods receipt(s)    Accepted: {receipts.Sum(x => x.AcceptedQuantity):N3}    Rejected: {receipts.Sum(x => x.RejectedQuantity):N3}";

            var dispatches = _dispatch.GetRegister()
                .Where(x => (!from.HasValue || x.DispatchDate.Date >= from.Value)
                    && (!to.HasValue || x.DispatchDate.Date <= to.Value)).ToList();
            DispatchGrid.ItemsSource = dispatches;
            DispatchSummaryText.Text = $"{dispatches.Count:N0} dispatch(es)    Dispatched quantity: {dispatches.Sum(x => x.TotalQuantity):N3}";

            var customerAnalysis = sales.GroupBy(x => new { x.PartyCode, x.PartyName })
                .Select(g => new CustomerAnalysisRow(g.Key.PartyCode, g.Key.PartyName, g.Count(),
                    g.Sum(x => x.TotalQuantity), g.Sum(x => x.GrossAmount), g.Sum(x => x.DiscountAmount),
                    g.Sum(x => x.NetAmount), pending.Where(p => p.PartyCode == g.Key.PartyCode).Sum(p => p.PendingQuantity)))
                .OrderByDescending(x => x.NetOrderValue).ThenBy(x => x.Customer).ToList();
            CustomerAnalysisGrid.ItemsSource = customerAnalysis;
            CustomerAnalysisSummaryText.Text = $"{customerAnalysis.Count:N0} customer(s)    Recorded order value: {customerAnalysis.Sum(x => x.NetOrderValue):N2}    Outstanding quantity: {customerAnalysis.Sum(x => x.OutstandingQuantity):N3}";

            var supplierAnalysis = purchases.GroupBy(x => new { x.SupplierCode, x.SupplierName })
                .Select(g => new SupplierAnalysisRow(g.Key.SupplierCode, g.Key.SupplierName, g.Count(),
                    g.Sum(x => x.OrderedQuantity), g.Sum(x => x.AcceptedQuantity), g.Sum(x => x.PendingQuantity),
                    g.Sum(x => x.OrderedLinesValue)))
                .OrderByDescending(x => x.RecordedOrderValue).ThenBy(x => x.Supplier).ToList();
            SupplierAnalysisGrid.ItemsSource = supplierAnalysis;
            SupplierAnalysisSummaryText.Text = $"{supplierAnalysis.Count:N0} supplier(s)    Recorded PO value: {supplierAnalysis.Sum(x => x.RecordedOrderValue):N2}    Pending quantity: {supplierAnalysis.Sum(x => x.PendingQuantity):N3}";

            var monthlyKeys = sales.Select(x => new DateTime(x.OrderDate.Year, x.OrderDate.Month, 1))
                .Concat(purchases.Select(x => new DateTime(x.OrderDate.Year, x.OrderDate.Month, 1)))
                .Concat(receipts.Select(x => new DateTime(x.ReceiptDate.Year, x.ReceiptDate.Month, 1)))
                .Concat(dispatches.Select(x => new DateTime(x.DispatchDate.Year, x.DispatchDate.Month, 1)))
                .Distinct().OrderBy(x => x).ToList();
            var monthly = monthlyKeys.Select(month => new MonthlyOperationsRow(month.ToString("MMM yyyy", CultureInfo.InvariantCulture),
                sales.Count(x => x.OrderDate.Year == month.Year && x.OrderDate.Month == month.Month),
                sales.Where(x => x.OrderDate.Year == month.Year && x.OrderDate.Month == month.Month).Sum(x => x.NetAmount),
                purchases.Count(x => x.OrderDate.Year == month.Year && x.OrderDate.Month == month.Month),
                purchases.Where(x => x.OrderDate.Year == month.Year && x.OrderDate.Month == month.Month).Sum(x => x.OrderedLinesValue),
                receipts.Count(x => x.ReceiptDate.Year == month.Year && x.ReceiptDate.Month == month.Month),
                receipts.Where(x => x.ReceiptDate.Year == month.Year && x.ReceiptDate.Month == month.Month).Sum(x => x.AcceptedQuantity),
                dispatches.Count(x => x.DispatchDate.Year == month.Year && x.DispatchDate.Month == month.Month),
                dispatches.Where(x => x.DispatchDate.Year == month.Year && x.DispatchDate.Month == month.Month).Sum(x => x.TotalQuantity)))
                .ToList();
            MonthlySummaryGrid.ItemsSource = monthly;
            MonthlySummaryText.Text = $"{monthly.Count:N0} month(s)    Customer order value: {monthly.Sum(x => x.CustomerOrderValue):N2}    Purchase order value: {monthly.Sum(x => x.PurchaseOrderValue):N2}";

            var inventoryReport = _inventoryIntelligence.GetReport();
            InventoryIntelligenceGrid.ItemsSource = inventoryReport.Rows;
            var inventorySummary = inventoryReport.Summary;
            InventoryIntelligenceSummaryText.Text =
                $"{inventorySummary.ItemCount:N0} active items    On hand: {inventorySummary.TotalOnHand:N3}    Reserved: {inventorySummary.TotalReserved:N3}    Available: {inventorySummary.TotalAvailable:N3}    Indicative value (items with cost): {inventorySummary.EstimatedValue:N2}    No cost: {inventorySummary.ItemsWithoutCost:N0}    Slow: {inventorySummary.SlowMovingItems:N0}    Non-moving: {inventorySummary.NonMovingItems:N0}";
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Unable to load reports", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void ApplyFilters_Click(object sender, RoutedEventArgs e) => LoadReports();

    private void ClearDates_Click(object sender, RoutedEventArgs e)
    {
        FromDateBox.SelectedDate = null;
        ToDateBox.SelectedDate = null;
        LoadReports();
    }

    private void RefreshAll_Click(object sender, RoutedEventArgs e) => LoadReports();

    private void ExportRows(string fileName, IEnumerable<string> headers, IEnumerable<IEnumerable<string?>> rows)
    {
        var csv = CsvExportService.ToCsv(headers, rows);
        var dialog = new SaveFileDialog
        {
            Title = "Export report to CSV",
            Filter = "CSV files (*.csv)|*.csv",
            DefaultExt = ".csv",
            AddExtension = true,
            FileName = fileName + "-" + DateTime.Now.ToString("yyyyMMdd-HHmm", CultureInfo.InvariantCulture) + ".csv"
        };
        if (dialog.ShowDialog(this) != true) return;
        try
        {
            File.WriteAllText(dialog.FileName, csv, new System.Text.UTF8Encoding(true));
            MessageBox.Show("Report exported successfully.", "UnitFlow360", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show("The report could not be saved. " + ex.Message, "Export failed",
                MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void ExportStock_Click(object sender, RoutedEventArgs e)
    {
        var rows = StockGrid.ItemsSource as IEnumerable<StockMovementReportRow> ?? Array.Empty<StockMovementReportRow>();
        ExportRows("UnitFlow360-Stock-Movements",
            new[] { "Date", "Document", "Movement Type", "Item Code", "Item Name", "Unit", "Quantity", "Reference", "Notes" },
            rows.Select(x => new string?[] { x.MovementDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                x.DocumentNumber, x.MovementType, x.ItemCode, x.ItemName, x.Unit,
                x.Quantity.ToString("0.###", CultureInfo.InvariantCulture), x.Reference, x.Notes }));
    }

    private void ExportSales_Click(object sender, RoutedEventArgs e)
    {
        var rows = SalesGrid.ItemsSource as IEnumerable<SalesOrderSummaryRow> ?? Array.Empty<SalesOrderSummaryRow>();
        ExportRows("UnitFlow360-Customer-Sales",
            new[] { "Order No.", "Date", "Customer Code", "Customer", "Status", "Lines", "Quantity", "Gross", "Discount", "Net Amount" },
            rows.Select(x => new string?[] { x.OrderNumber, x.OrderDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                x.PartyCode, x.PartyName, x.Status, x.LineCount.ToString(CultureInfo.InvariantCulture),
                x.TotalQuantity.ToString("0.###", CultureInfo.InvariantCulture), x.GrossAmount.ToString("0.00", CultureInfo.InvariantCulture),
                x.DiscountAmount.ToString("0.00", CultureInfo.InvariantCulture), x.NetAmount.ToString("0.00", CultureInfo.InvariantCulture) }));
    }

    private void ExportPending_Click(object sender, RoutedEventArgs e)
    {
        var rows = PendingGrid.ItemsSource as IEnumerable<PendingOrderAgeingRow> ?? Array.Empty<PendingOrderAgeingRow>();
        ExportRows("UnitFlow360-Pending-Orders",
            new[] { "Order No.", "Date", "Age Days", "Party Code", "Customer", "Status", "Lines", "Ordered", "Dispatched", "Pending" },
            rows.Select(x => new string?[] { x.OrderNumber, x.OrderDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                x.AgeDays.ToString(CultureInfo.InvariantCulture), x.PartyCode, x.PartyName, x.Status,
                x.LineCount.ToString(CultureInfo.InvariantCulture), x.OrderedQuantity.ToString("0.###", CultureInfo.InvariantCulture),
                x.DispatchedQuantity.ToString("0.###", CultureInfo.InvariantCulture), x.PendingQuantity.ToString("0.###", CultureInfo.InvariantCulture) }));
    }

    private void ExportPurchases_Click(object sender, RoutedEventArgs e)
    {
        var rows = PurchaseGrid.ItemsSource as IEnumerable<PurchaseOrderRegisterRow> ?? Array.Empty<PurchaseOrderRegisterRow>();
        ExportRows("UnitFlow360-Supplier-Purchases",
            new[] { "PO No.", "Date", "Supplier Code", "Supplier", "Status", "Lines", "Ordered Qty", "Accepted Qty", "Pending Qty", "Order Value" },
            rows.Select(x => new string?[] { x.OrderNumber, x.OrderDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                x.SupplierCode, x.SupplierName, x.Status, x.LineCount.ToString(CultureInfo.InvariantCulture),
                x.OrderedQuantity.ToString("0.###", CultureInfo.InvariantCulture), x.AcceptedQuantity.ToString("0.###", CultureInfo.InvariantCulture),
                x.PendingQuantity.ToString("0.###", CultureInfo.InvariantCulture), x.OrderedLinesValue.ToString("0.00", CultureInfo.InvariantCulture) }));
    }

    private void ExportReceipts_Click(object sender, RoutedEventArgs e)
    {
        var rows = ReceiptGrid.ItemsSource as IEnumerable<GoodsReceiptRegisterRow> ?? Array.Empty<GoodsReceiptRegisterRow>();
        ExportRows("UnitFlow360-Goods-Receipts",
            new[] { "GRN No.", "Date", "PO No.", "Supplier", "Challan", "Lines", "Accepted", "Rejected" },
            rows.Select(x => new string?[] { x.ReceiptNumber, x.ReceiptDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                x.PurchaseOrderNumber, x.SupplierName, x.ChallanNumber, x.LineCount.ToString(CultureInfo.InvariantCulture),
                x.AcceptedQuantity.ToString("0.###", CultureInfo.InvariantCulture), x.RejectedQuantity.ToString("0.###", CultureInfo.InvariantCulture) }));
    }

    private void ExportDispatch_Click(object sender, RoutedEventArgs e)
    {
        var rows = DispatchGrid.ItemsSource as IEnumerable<DispatchRegisterRow> ?? Array.Empty<DispatchRegisterRow>();
        ExportRows("UnitFlow360-Dispatch-Delivery",
            new[] { "Dispatch No.", "Date", "Party Code", "Customer", "Transporter", "Vehicle", "LR/Bilty", "Lines", "Quantity", "Status" },
            rows.Select(x => new string?[] { x.DispatchNumber, x.DispatchDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                x.PartyCode, x.PartyName, x.Transporter, x.VehicleNumber, x.LrNumber,
                x.LineCount.ToString(CultureInfo.InvariantCulture), x.TotalQuantity.ToString("0.###", CultureInfo.InvariantCulture), x.Status }));
    }

    private void Close_Click(object sender, RoutedEventArgs e) => Close();

    private static object? ReadPropertyPath(object? item, string path)
    {
        foreach (var part in path.Split('.')) { if (item is null) return null; item = item.GetType().GetProperty(part, BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase)?.GetValue(item); }
        return item;
    }

    private static XlsxSheet SheetFromGrid(string name, DataGrid grid)
    {
        var columns = grid.Columns.Where(c => c.Visibility == Visibility.Visible).OrderBy(c => c.DisplayIndex).ToList();
        var headers = columns.Select(c => c.Header?.ToString() ?? "").ToList();
        var rows = new List<IReadOnlyList<string?>>();
        if (grid.ItemsSource is System.Collections.IEnumerable items)
        foreach (var item in items)
        {
            if (item is null) continue;
            var row = new List<string?>();
            foreach (var column in columns)
            {
                var path = (column as DataGridTextColumn)?.Binding is System.Windows.Data.Binding binding ? binding.Path?.Path : null;
                var value = path is null ? null : ReadPropertyPath(item, path);
                row.Add(value is IFormattable formattable ? formattable.ToString(null, CultureInfo.InvariantCulture) : value?.ToString());
            }
            rows.Add(row);
        }
        return new XlsxSheet(name, headers, rows);
    }

    private void ExportExcel_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new SaveFileDialog { Title = "Export all reports to Excel", Filter = "Excel Workbook (*.xlsx)|*.xlsx", DefaultExt = ".xlsx", AddExtension = true,
            FileName = "UnitFlow360-Reports-" + DateTime.Now.ToString("yyyyMMdd-HHmm", CultureInfo.InvariantCulture) + ".xlsx" };
        if (dialog.ShowDialog(this) != true) return;
        try
        {
            XlsxExportService.Write(dialog.FileName, new[] { SheetFromGrid("Stock Movements", StockGrid), SheetFromGrid("Customer Orders", SalesGrid),
                SheetFromGrid("Pending Orders", PendingGrid), SheetFromGrid("Purchase Orders", PurchaseGrid), SheetFromGrid("Goods Receipts", ReceiptGrid),
                SheetFromGrid("Dispatch Delivery", DispatchGrid), SheetFromGrid("Customer Analysis", CustomerAnalysisGrid),\n                SheetFromGrid("Supplier Analysis", SupplierAnalysisGrid), SheetFromGrid("Monthly Summary", MonthlySummaryGrid),
                SheetFromGrid("Inventory Intelligence", InventoryIntelligenceGrid) });
            MessageBox.Show("Excel workbook exported with ten report worksheets.", "UnitFlow360", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex) { MessageBox.Show("The workbook could not be saved. " + ex.Message, "Excel export failed", MessageBoxButton.OK, MessageBoxImage.Warning); }
    }

    private void ExportInventoryIntelligence_Click(object sender, RoutedEventArgs e)
    {
        var rows = InventoryIntelligenceGrid.ItemsSource as IEnumerable<InventoryIntelligenceRow>
            ?? Array.Empty<InventoryIntelligenceRow>();
        ExportRows("UnitFlow360-Inventory-Intelligence",
            new[] { "Item Code", "Item Name", "Category", "Unit", "On Hand", "Reserved", "Available",
                "Last Inbound", "Stock Age Days", "Last Movement", "Days Since Movement",
                "Last Recorded PO Cost", "Indicative Stock Value", "Movement Status" },
            rows.Select(x => new string?[] { x.ItemCode, x.ItemName, x.Category, x.Unit,
                x.OnHand.ToString("0.###", CultureInfo.InvariantCulture),
                x.Reserved.ToString("0.###", CultureInfo.InvariantCulture),
                x.Available.ToString("0.###", CultureInfo.InvariantCulture),
                x.LastInboundDate?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) ?? "",
                x.StockAgeDays?.ToString(CultureInfo.InvariantCulture) ?? "",
                x.LastMovementDate?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) ?? "",
                x.DaysSinceMovement?.ToString(CultureInfo.InvariantCulture) ?? "",
                x.LastRecordedPurchaseCost?.ToString("0.00", CultureInfo.InvariantCulture) ?? "",
                x.EstimatedStockValue?.ToString("0.00", CultureInfo.InvariantCulture) ?? "",
                x.MovementStatus }));
    }

    private void PrintCurrent_Click(object sender, RoutedEventArgs e)
    {
        if (ReportsTabs.SelectedContent is not Grid host) return;
        var grid = host.Children.OfType<DataGrid>().FirstOrDefault();
        if (grid is null) return;
        try
        {
            var columns = grid.Columns.Where(c => c.Visibility == Visibility.Visible).OrderBy(c => c.DisplayIndex).ToList();
            var document = new FlowDocument { PageWidth = 1122.5, PageHeight = 793.7, PagePadding = new Thickness(28), ColumnWidth = double.PositiveInfinity, FontFamily = new FontFamily("Arial"), FontSize = 8 };
            document.Blocks.Add(new Paragraph(new Run("UNITFLOW360 — " + (ReportsTabs.SelectedItem as TabItem)?.Header?.ToString()?.ToUpperInvariant())) { FontSize = 16, FontWeight = FontWeights.Bold, TextAlignment = TextAlignment.Center });
            var (from, to) = SelectedRange();
            document.Blocks.Add(new Paragraph(new Run($"Period: {from?.ToString("dd-MMM-yyyy") ?? "All"} to {to?.ToString("dd-MMM-yyyy") ?? "All"}    Generated: {DateTime.Now:dd-MMM-yyyy HH:mm}")));
            var table = new Table { CellSpacing = 0, BorderBrush = Brushes.Gray, BorderThickness = new Thickness(0.4) };
            foreach (var _ in columns) table.Columns.Add(new TableColumn { Width = new GridLength(1, GridUnitType.Star) });
            var group = new TableRowGroup(); table.RowGroups.Add(group);
            var header = new TableRow { Background = new SolidColorBrush(Color.FromRgb(23, 50, 77)), Foreground = Brushes.White, FontWeight = FontWeights.Bold };
            foreach (var column in columns) header.Cells.Add(PrintCell(column.Header?.ToString() ?? ""));
            group.Rows.Add(header);
            if (grid.ItemsSource is System.Collections.IEnumerable items)
            foreach (var item in items)
            {
                if (item is null) continue;
                var row = new TableRow();
                foreach (var column in columns)
                {
                    var path = (column as DataGridTextColumn)?.Binding is System.Windows.Data.Binding binding ? binding.Path?.Path : null;
                    var value = path is null ? null : ReadPropertyPath(item, path);
                    row.Cells.Add(PrintCell(value is IFormattable formattable ? formattable.ToString(null, CultureInfo.CurrentCulture) ?? "" : value?.ToString() ?? ""));
                }
                group.Rows.Add(row);
            }
            document.Blocks.Add(table);
            var print = new PrintDialog();
            if (print.ShowDialog(this) == true) { var paginator = ((IDocumentPaginatorSource)document).DocumentPaginator; paginator.PageSize = new Size(print.PrintableAreaWidth, print.PrintableAreaHeight); print.PrintDocument(paginator, "UnitFlow360 Report"); }
        }
        catch (Exception ex) { MessageBox.Show("The report could not be printed. " + ex.Message, "Print failed", MessageBoxButton.OK, MessageBoxImage.Warning); }
    }

    private static TableCell PrintCell(string value) => new(new Paragraph(new Run(value)) { Margin = new Thickness(3, 2, 3, 2) }) { BorderBrush = Brushes.LightGray, BorderThickness = new Thickness(0.3) };

}
