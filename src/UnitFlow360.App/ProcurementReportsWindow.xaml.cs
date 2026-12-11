using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using UnitFlow360.Infrastructure.Services;

namespace UnitFlow360.App;

public partial class ProcurementReportsWindow : Window
{
    private readonly ProcurementAnalyticsService _service = new();
    private readonly SupplierReturnService _supplierReturnService = new();
    private IReadOnlyList<SupplierPurchaseSummary> _supplierRows = Array.Empty<SupplierPurchaseSummary>();
    private IReadOnlyList<ItemPurchaseHistoryRow> _itemRows = Array.Empty<ItemPurchaseHistoryRow>();
    private IReadOnlyList<OverduePurchaseOrderRow> _overdueRows = Array.Empty<OverduePurchaseOrderRow>();
    private IReadOnlyList<MonthlyPurchaseSummary> _monthlyRows = Array.Empty<MonthlyPurchaseSummary>();
    private IReadOnlyList<SupplierReturnRegisterRow> _supplierReturnRows = Array.Empty<SupplierReturnRegisterRow>();
    private IReadOnlyList<SupplierReturnRegisterRow> _pendingReplacementRows = Array.Empty<SupplierReturnRegisterRow>();

    public ProcurementReportsWindow()
    {
        InitializeComponent();
        AsOfDatePicker.SelectedDate = DateTime.Today;
        RefreshAll();
    }

    private DateTime AsOfDate => AsOfDatePicker.SelectedDate ?? DateTime.Today;

    private void RefreshAll()
    {
        RefreshDashboard();
        RefreshSuppliers();
        RefreshItems();
        RefreshOverdue();
        RefreshMonthly();
        RefreshSupplierReturns();
    }

    private void RefreshDashboard()
    {
        var s = _service.GetDashboard(AsOfDate);
        OpenOrdersValue.Text = s.OpenPurchaseOrders.ToString("N0");
        OverdueOrdersValue.Text = s.OverduePurchaseOrders.ToString("N0");
        PendingQtyValue.Text = s.TotalPendingQuantity.ToString("N3");
        PendingValueValue.Text = s.TotalPendingValue.ToString("N2");
        MonthOrderedValue.Text = s.CurrentMonthOrderedValue.ToString("N2");
        MonthReceiptValue.Text = $"{s.CurrentMonthAcceptedQuantity:N3} / {s.CurrentMonthRejectedQuantity:N3}";
    }

    private void RefreshSuppliers()
    {
        _supplierRows = _service.GetSupplierSummary(SupplierFromDate.SelectedDate, SupplierToDate.SelectedDate, SupplierSearchBox.Text);
        SupplierGrid.ItemsSource = _supplierRows;
    }

    private void RefreshItems()
    {
        _itemRows = _service.GetItemPurchaseHistory(ItemFromDate.SelectedDate, ItemToDate.SelectedDate, ItemSearchBox.Text);
        ItemGrid.ItemsSource = _itemRows;
    }

    private void RefreshOverdue()
    {
        _overdueRows = _service.GetOverduePurchaseOrders(AsOfDate);
        OverdueGrid.ItemsSource = _overdueRows;
    }

    private void RefreshSupplierReturns()
    {
        _supplierReturnRows = _supplierReturnService.GetRegister(SupplierReturnSearchBox.Text);
        _pendingReplacementRows = _supplierReturnRows.Where(x => !string.Equals(x.ReplacementStatus, "Received", StringComparison.OrdinalIgnoreCase)).ToList();
        SupplierReturnGrid.ItemsSource = _supplierReturnRows;
        PendingReplacementGrid.ItemsSource = _pendingReplacementRows;
    }

    private void RefreshMonthly()
    {
        if (!int.TryParse(YearBox.Text, out var year) || year < 2000 || year > 2200)
            throw new InvalidOperationException("Enter a valid year between 2000 and 2200.");
        _monthlyRows = _service.GetMonthlySummary(year);
        MonthlyGrid.ItemsSource = _monthlyRows;
    }

    private void RefreshAll_Click(object sender, RoutedEventArgs e)
    {
        try { RefreshAll(); }
        catch (Exception ex) { MessageBox.Show(ex.Message, "Report refresh failed", MessageBoxButton.OK, MessageBoxImage.Warning); }
    }

    private void RefreshDashboard_Click(object sender, RoutedEventArgs e)
    {
        try { RefreshDashboard(); RefreshOverdue(); }
        catch (Exception ex) { MessageBox.Show(ex.Message, "Dashboard refresh failed", MessageBoxButton.OK, MessageBoxImage.Warning); }
    }

    private void AsOfDate_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (OverdueGrid is null) return;
        try { RefreshDashboard(); RefreshOverdue(); }
        catch (Exception ex) { MessageBox.Show(ex.Message, "Report refresh failed", MessageBoxButton.OK, MessageBoxImage.Warning); }
    }

    private void SupplierRefresh_Click(object sender, RoutedEventArgs e) => Safe(RefreshSuppliers);
    private void ItemRefresh_Click(object sender, RoutedEventArgs e) => Safe(RefreshItems);
    private void MonthlyRefresh_Click(object sender, RoutedEventArgs e) => Safe(RefreshMonthly);
    private void SupplierReturnRefresh_Click(object sender, RoutedEventArgs e) => Safe(RefreshSupplierReturns);
    private void Safe(Action action) { try { action(); } catch (Exception ex) { MessageBox.Show(ex.Message, "Report refresh failed", MessageBoxButton.OK, MessageBoxImage.Warning); } }

    private void SupplierExport_Click(object sender, RoutedEventArgs e) => Export("UnitFlow360-Supplier-Purchase-Summary",
        CsvExportService.ToCsv(new[] { "Supplier ID", "Supplier Code", "Supplier", "PO Count", "Ordered Qty", "Accepted Qty", "Pending Qty", "Ordered Value", "Last Order Date" },
            _supplierRows.Select(x => new[] { x.SupplierId.ToString(CultureInfo.InvariantCulture), x.SupplierCode, x.SupplierName,
                x.PurchaseOrderCount.ToString(CultureInfo.InvariantCulture), F(x.OrderedQuantity), F(x.AcceptedQuantity), F(x.PendingQuantity),
                F(x.OrderedValue), x.LastOrderDate?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) ?? "" })));

    private void ItemExport_Click(object sender, RoutedEventArgs e) => Export("UnitFlow360-Item-Purchase-History",
        CsvExportService.ToCsv(new[] { "Item ID", "Item Code", "Item", "Unit", "PO Count", "Ordered Qty", "Accepted Qty", "Rejected Qty", "Pending Qty", "Average Cost", "Last Cost", "Last Purchase Date" },
            _itemRows.Select(x => new[] { x.ItemId.ToString(CultureInfo.InvariantCulture), x.ItemCode, x.ItemName, x.Unit,
                x.PurchaseOrderCount.ToString(CultureInfo.InvariantCulture), F(x.OrderedQuantity), F(x.AcceptedQuantity), F(x.RejectedQuantity),
                F(x.PendingQuantity), F(x.AverageUnitCost), F(x.LastUnitCost), x.LastPurchaseDate?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) ?? "" })));

    private void OverdueExport_Click(object sender, RoutedEventArgs e) => Export("UnitFlow360-Overdue-Purchase-Orders",
        CsvExportService.ToCsv(new[] { "PO Number", "Order Date", "Expected Date", "Supplier Code", "Supplier", "Pending Lines", "Pending Qty", "Pending Value", "Days Overdue" },
            _overdueRows.Select(x => new[] { x.OrderNumber, D(x.OrderDate), D(x.ExpectedDate), x.SupplierCode, x.SupplierName,
                x.PendingLines.ToString(CultureInfo.InvariantCulture), F(x.PendingQuantity), F(x.PendingValue), x.DaysOverdue.ToString(CultureInfo.InvariantCulture) })));

    private void MonthlyExport_Click(object sender, RoutedEventArgs e) => Export("UnitFlow360-Monthly-Purchase-Summary",
        CsvExportService.ToCsv(new[] { "Year", "Month", "PO Count", "Ordered Value", "Accepted Qty", "Rejected Qty" },
            _monthlyRows.Select(x => new[] { x.Year.ToString(CultureInfo.InvariantCulture), x.Month.ToString("00", CultureInfo.InvariantCulture),
                x.PurchaseOrderCount.ToString(CultureInfo.InvariantCulture), F(x.OrderedValue), F(x.AcceptedQuantity), F(x.RejectedQuantity) })));

    private void SupplierReturnExport_Click(object sender, RoutedEventArgs e) => Export("UnitFlow360-Supplier-Return-Register",
        CsvExportService.ToCsv(new[] { "Return Number", "Return Date", "Supplier ID", "Supplier", "Status", "Replacement Status", "Replacement PO", "Line Count", "Total Qty" },
            _supplierReturnRows.Select(x => new[] { x.ReturnNumber, D(x.ReturnDate), x.SupplierId.ToString(CultureInfo.InvariantCulture),
                x.SupplierName, x.Status, x.ReplacementStatus, x.ReplacementPurchaseOrderNumber ?? "",
                x.LineCount.ToString(CultureInfo.InvariantCulture), F(x.TotalQuantity) })));

    private void PendingReplacementExport_Click(object sender, RoutedEventArgs e) => Export("UnitFlow360-Pending-Replacements",
        CsvExportService.ToCsv(new[] { "Return Number", "Return Date", "Supplier", "Replacement Status", "Replacement PO", "Line Count", "Total Qty" },
            _pendingReplacementRows.Select(x => new[] { x.ReturnNumber, D(x.ReturnDate), x.SupplierName,
                x.ReplacementStatus, x.ReplacementPurchaseOrderNumber ?? "", x.LineCount.ToString(CultureInfo.InvariantCulture), F(x.TotalQuantity) })));

    private static string F(decimal value) => value.ToString("0.###", CultureInfo.InvariantCulture);
    private static string D(DateTime value) => value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    private void Export(string name, string csv)
    {
        var dialog = new SaveFileDialog { Filter = "CSV files (*.csv)|*.csv", DefaultExt = ".csv", AddExtension = true,
            FileName = name + "-" + DateTime.Now.ToString("yyyyMMdd-HHmm", CultureInfo.InvariantCulture) + ".csv" };
        if (dialog.ShowDialog(this) != true) return;
        try { File.WriteAllText(dialog.FileName, csv, new System.Text.UTF8Encoding(true)); MessageBox.Show("CSV exported successfully."); }
        catch (Exception ex) { MessageBox.Show(ex.Message, "Export failed", MessageBoxButton.OK, MessageBoxImage.Warning); }
    }
}