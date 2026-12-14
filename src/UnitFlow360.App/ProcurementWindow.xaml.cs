using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using UnitFlow360.Infrastructure.Services;

namespace UnitFlow360.App;

public partial class ProcurementWindow : Window
{
    private readonly ProcurementService _service = new();

    public ProcurementWindow()
    {
        InitializeComponent();
        LoadPurchaseOrders();
        LoadGoodsReceipts();
        LoadPurchaseRequests();
    }

    private string SelectedStatus => (StatusBox.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "All";
    private string? SelectedOrderNumber => (PurchaseOrdersGrid.SelectedItem as PurchaseOrderRegisterRow)?.OrderNumber;
    private string? SelectedRequestNumber => (PurchaseRequestsGrid.SelectedItem as PurchaseRequestRegisterRow)?.RequestNumber;

    private void LoadPurchaseOrders() => PurchaseOrdersGrid.ItemsSource = _service.GetPurchaseOrders(SearchBox.Text, SelectedStatus);
    private void LoadGoodsReceipts() => GoodsReceiptsGrid.ItemsSource = _service.GetGoodsReceipts(ReceiptSearchBox.Text);
    private void LoadPurchaseRequests() => PurchaseRequestsGrid.ItemsSource = _service.GetPurchaseRequests(RequestSearchBox.Text, (RequestStatusBox.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "All");
    private void Search_TextChanged(object sender, TextChangedEventArgs e) { if (PurchaseOrdersGrid is not null) LoadPurchaseOrders(); }
    private void Status_SelectionChanged(object sender, SelectionChangedEventArgs e) { if (PurchaseOrdersGrid is not null) LoadPurchaseOrders(); }
    private void ReceiptSearch_TextChanged(object sender, TextChangedEventArgs e) { if (GoodsReceiptsGrid is not null) LoadGoodsReceipts(); }
    private void RequestSearch_TextChanged(object sender, TextChangedEventArgs e) { if (PurchaseRequestsGrid is not null) LoadPurchaseRequests(); }
    private void RequestStatus_SelectionChanged(object sender, SelectionChangedEventArgs e) { if (PurchaseRequestsGrid is not null) LoadPurchaseRequests(); }

    private void Refresh_Click(object sender, RoutedEventArgs e) { LoadPurchaseOrders(); LoadGoodsReceipts(); LoadPurchaseRequests(); }

    private void Batch2_Click(object sender, RoutedEventArgs e)
    {
        var window = new ProcurementBatch2Window { Owner = this };
        window.ShowDialog();
        LoadPurchaseOrders();
        LoadPurchaseRequests();
        LoadGoodsReceipts();
    }

    private void Reports_Click(object sender, RoutedEventArgs e)
    {
        new ProcurementReportsWindow { Owner = this }.ShowDialog();
    }

    private void SupplierReturns_Click(object sender, RoutedEventArgs e)
    {
        new SupplierReturnsWindow { Owner = this }.ShowDialog();
        LoadPurchaseOrders();
        LoadGoodsReceipts();
    }

    private void NewPurchaseOrder_Click(object sender, RoutedEventArgs e)
    {
        if (new PurchaseOrderEditorWindow { Owner = this }.ShowDialog() == true) LoadPurchaseOrders();
    }

    private void ConfirmPurchaseOrder_Click(object sender, RoutedEventArgs e)
    {
        if (SelectedOrderNumber is not string number) { MessageBox.Show("Select a purchase order first."); return; }
        if (MessageBox.Show($"Confirm purchase order {number}? It will become available for goods receipt.", "Confirm Purchase Order",
            MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
        try { _service.ConfirmPurchaseOrder(number); LoadPurchaseOrders(); }
        catch (Exception ex) { MessageBox.Show(ex.Message, "Unable to confirm purchase order", MessageBoxButton.OK, MessageBoxImage.Warning); }
    }

    private void ReceiveGoods_Click(object sender, RoutedEventArgs e)
    {
        if (SelectedOrderNumber is not string number) { MessageBox.Show("Select a confirmed purchase order first."); return; }
        try
        {
            if (new GoodsReceiptEditorWindow(number) { Owner = this }.ShowDialog() == true)
            { LoadPurchaseOrders(); LoadGoodsReceipts(); }
        }
        catch (Exception ex) { MessageBox.Show(ex.Message, "Unable to open goods receipt", MessageBoxButton.OK, MessageBoxImage.Warning); }
    }

    private void NewPurchaseRequest_Click(object sender, RoutedEventArgs e)
    {
        if (new PurchaseRequestEditorWindow { Owner = this }.ShowDialog() == true) LoadPurchaseRequests();
    }

    private void EditPurchaseRequest_Click(object sender, RoutedEventArgs e)
    {
        if (SelectedRequestNumber is not string number) { MessageBox.Show("Select a purchase request first."); return; }
        try
        {
            var request = _service.GetPurchaseRequest(number)
                ?? throw new InvalidOperationException("Purchase request was not found.");
            if (request.Status != "Draft")
                throw new InvalidOperationException("Only draft purchase requests can be edited.");
            if (new PurchaseRequestEditorWindow(request) { Owner = this }.ShowDialog() == true)
                LoadPurchaseRequests();
        }
        catch (Exception ex) { App.ShowRecoverableError(ex, "Unable to edit purchase request."); }
    }

    private void ApprovePurchaseRequest_Click(object sender, RoutedEventArgs e)
    {
        if (SelectedRequestNumber is not string number) { MessageBox.Show("Select a purchase request first."); return; }
        if (MessageBox.Show($"Approve purchase request {number}?", "Approve Request",
                MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
        try { _service.SetPurchaseRequestStatus(number, "Approved"); LoadPurchaseRequests(); }
        catch (Exception ex) { App.ShowRecoverableError(ex, "Unable to approve purchase request."); }
    }

    private void CancelPurchaseRequest_Click(object sender, RoutedEventArgs e)
    {
        if (SelectedRequestNumber is not string number) { MessageBox.Show("Select a purchase request first."); return; }
        if (MessageBox.Show($"Cancel purchase request {number}? This cannot be undone.", "Cancel Request",
                MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes) return;
        try { _service.SetPurchaseRequestStatus(number, "Cancelled"); LoadPurchaseRequests(); }
        catch (Exception ex) { App.ShowRecoverableError(ex, "Unable to cancel purchase request."); }
    }

    private void ConvertPurchaseRequest_Click(object sender, RoutedEventArgs e)
    {
        if (SelectedRequestNumber is not string number) { MessageBox.Show("Select a purchase request first."); return; }
        try
        {
            var request = _service.GetPurchaseRequest(number)
                ?? throw new InvalidOperationException("Purchase request was not found.");
            if (request.Status != "Approved")
                throw new InvalidOperationException("Approve the purchase request before converting it.");
            if (new PurchaseOrderEditorWindow(request) { Owner = this }.ShowDialog() == true)
            {
                LoadPurchaseRequests();
                LoadPurchaseOrders();
            }
        }
        catch (Exception ex) { App.ShowRecoverableError(ex, "Unable to convert purchase request."); }
    }

    private void ExportPurchaseOrders_Click(object sender, RoutedEventArgs e)
    {
        var rows = _service.GetPurchaseOrders(SearchBox.Text, SelectedStatus);
        var csv = CsvExportService.ToCsv(new[] { "PO Number", "Date", "Expected Date", "Supplier Code", "Supplier",
            "Status", "Lines", "Order Value", "Ordered Qty", "Accepted Qty", "Pending Qty" },
            rows.Select(x => new[] { x.OrderNumber, x.OrderDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                x.ExpectedDate?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) ?? "", x.SupplierCode, x.SupplierName,
                x.Status, x.LineCount.ToString(CultureInfo.InvariantCulture), x.OrderedLinesValue.ToString("0.00", CultureInfo.InvariantCulture),
                x.OrderedQuantity.ToString("0.###", CultureInfo.InvariantCulture), x.AcceptedQuantity.ToString("0.###", CultureInfo.InvariantCulture),
                x.PendingQuantity.ToString("0.###", CultureInfo.InvariantCulture) }));
        ExportCsv(csv, "UnitFlow360-Purchase-Orders");
    }

    private void ExportReceipts_Click(object sender, RoutedEventArgs e)
    {
        var rows = _service.GetGoodsReceipts(ReceiptSearchBox.Text);
        var csv = CsvExportService.ToCsv(new[] { "GRN Number", "Receipt Date", "Purchase Order", "Supplier",
            "Challan Number", "Lines", "Accepted Qty", "Rejected Qty" },
            rows.Select(x => new[] { x.ReceiptNumber, x.ReceiptDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                x.PurchaseOrderNumber, x.SupplierName, x.ChallanNumber ?? "", x.LineCount.ToString(CultureInfo.InvariantCulture),
                x.AcceptedQuantity.ToString("0.###", CultureInfo.InvariantCulture), x.RejectedQuantity.ToString("0.###", CultureInfo.InvariantCulture) }));
        ExportCsv(csv, "UnitFlow360-Goods-Receipts");
    }

    private void ExportCsv(string csv, string name)
    {
        var dialog = new Microsoft.Win32.SaveFileDialog { Filter = "CSV files (*.csv)|*.csv", DefaultExt = ".csv",
            AddExtension = true, FileName = name + "-" + DateTime.Now.ToString("yyyyMMdd-HHmm", CultureInfo.InvariantCulture) + ".csv" };
        if (dialog.ShowDialog(this) != true) return;
        try { File.WriteAllText(dialog.FileName, csv, new System.Text.UTF8Encoding(true)); MessageBox.Show("CSV exported successfully."); }
        catch (Exception ex) { MessageBox.Show(ex.Message, "Export failed", MessageBoxButton.OK, MessageBoxImage.Warning); }
    }
}