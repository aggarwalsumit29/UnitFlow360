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

public partial class ReportsCentreWindow : Window
{
    private readonly StockMovementReportService _stock = new();
    private readonly SalesOrderService _sales = new();
    private readonly ProcurementService _procurement = new();
    private readonly DispatchService _dispatch = new();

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
}
