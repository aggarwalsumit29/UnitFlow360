using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows;
using UnitFlow360.Infrastructure.Services;

namespace UnitFlow360.App;

public sealed record GoodsReceiptItemOption(int Id, string DisplayName, string ItemCode, string ItemName, decimal PendingQuantity);
public sealed record GoodsReceiptDraftLine(int PurchaseOrderLineId, string ItemCode, string ItemName,
    decimal PendingQuantity, decimal AcceptedQuantity, decimal RejectedQuantity, string? RejectionReason);

public partial class GoodsReceiptEditorWindow : Window
{
    private readonly ProcurementService _service = new();
    private readonly string _orderNumber;
    private readonly IReadOnlyList<GoodsReceiptItemOption> _options;
    private readonly ObservableCollection<GoodsReceiptDraftLine> _lines = new();

    public GoodsReceiptEditorWindow(string orderNumber)
    {
        InitializeComponent();
        _orderNumber = orderNumber;
        var order = _service.GetPurchaseOrder(orderNumber)
            ?? throw new InvalidOperationException("Purchase order was not found.");
        if (order.Status is not ("Ordered" or "PartiallyReceived"))
            throw new InvalidOperationException("Only confirmed purchase orders with pending quantities can receive goods.");
        OrderNumberText.Text = $"{order.OrderNumber}  |  {order.SupplierName}";
        ReceiptDatePicker.SelectedDate = DateTime.Today;
        _options = order.Lines.Where(x => x.PendingQuantity > 0)
            .Select(x => new GoodsReceiptItemOption(x.Id, $"{x.ItemCode} - {x.ItemName} (Pending: {x.PendingQuantity:0.###})",
                x.ItemCode, x.ItemName, x.PendingQuantity)).ToList();
        ItemBox.ItemsSource = _options;
        if (ItemBox.Items.Count > 0) ItemBox.SelectedIndex = 0;
        LinesGrid.ItemsSource = _lines;
    }

    private void AddLine_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            if (ItemBox.SelectedItem is not GoodsReceiptItemOption item) throw new InvalidOperationException("Select a pending purchase order line.");
            if (!decimal.TryParse(AcceptedBox.Text, NumberStyles.Number, CultureInfo.CurrentCulture, out var accepted) || accepted < 0)
                throw new InvalidOperationException("Enter a valid accepted quantity (zero is allowed).");
            if (!decimal.TryParse(RejectedBox.Text, NumberStyles.Number, CultureInfo.CurrentCulture, out var rejected) || rejected < 0)
                throw new InvalidOperationException("Enter a valid rejected quantity (zero is allowed).");
            if (accepted + rejected <= 0 || accepted + rejected > item.PendingQuantity)
                throw new InvalidOperationException($"Accepted plus rejected quantity must be positive and cannot exceed pending quantity {item.PendingQuantity:0.###}.");
            if (_lines.Any(x => x.PurchaseOrderLineId == item.Id)) throw new InvalidOperationException("This line is already added.");
            if (rejected > 0 && string.IsNullOrWhiteSpace(ReasonBox.Text))
                throw new InvalidOperationException("Enter a reason for rejected goods.");
            _lines.Add(new GoodsReceiptDraftLine(item.Id, item.ItemCode, item.ItemName, item.PendingQuantity,
                accepted, rejected, ReasonBox.Text.Trim()));
            AcceptedBox.Clear(); RejectedBox.Clear(); ReasonBox.Clear();
        }
        catch (Exception ex) { MessageBox.Show(ex.Message, "Add receipt line", MessageBoxButton.OK, MessageBoxImage.Warning); }
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            if (_lines.Count == 0) throw new InvalidOperationException("Add at least one receipt line.");
            var number = _service.ReceiveGoods(_orderNumber, ReceiptDatePicker.SelectedDate ?? DateTime.Today,
                _lines.Select(x => new GoodsReceiptLineInput(x.PurchaseOrderLineId, x.AcceptedQuantity,
                    x.RejectedQuantity, x.RejectionReason)), ChallanBox.Text, NotesBox.Text);
            MessageBox.Show($"Goods receipt {number} posted. Accepted goods have been added to inventory.", "UnitFlow360",
                MessageBoxButton.OK, MessageBoxImage.Information);
            DialogResult = true;
        }
        catch (Exception ex) { MessageBox.Show(ex.Message, "Unable to post goods receipt", MessageBoxButton.OK, MessageBoxImage.Warning); }
    }

    private void Cancel_Click(object sender, RoutedEventArgs e) => DialogResult = false;
}