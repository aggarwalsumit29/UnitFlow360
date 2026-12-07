using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows;
using Microsoft.EntityFrameworkCore;
using UnitFlow360.Infrastructure.Data;
using UnitFlow360.Infrastructure.Services;

namespace UnitFlow360.App;

public sealed record ProcurementSupplierOption(int Id, string DisplayName);
public sealed record PurchaseItemOption(int Id, string Code, string Name, string Unit, string DisplayName);
public sealed class PurchaseOrderDraftLine(int itemId, string itemCode, string itemName, string unit, decimal quantity, decimal unitCost)
{
    public int ItemId { get; } = itemId;
    public string ItemCode { get; } = itemCode;
    public string ItemName { get; } = itemName;
    public string Unit { get; } = unit;
    public decimal Quantity { get; } = quantity;
    public decimal UnitCost { get; set; } = unitCost;
    public decimal LineValue => Quantity * UnitCost;
}

public partial class PurchaseOrderEditorWindow : Window
{
    private readonly ProcurementService _service = new();
    private readonly ObservableCollection<PurchaseOrderDraftLine> _lines = new();
    private readonly IReadOnlyList<PurchaseItemOption> _items;
    private string? _sourceRequestNumber;

    public PurchaseOrderEditorWindow()
    {
        InitializeComponent();
        using var db = DatabaseBootstrapper.CreateDbContext();
        SupplierBox.ItemsSource = db.Suppliers.AsNoTracking().Where(x => x.IsActive).OrderBy(x => x.Name)
            .Select(x => new ProcurementSupplierOption(x.Id, x.Code + " - " + x.Name)).ToList();
        _items = db.Items.AsNoTracking().Where(x => x.IsActive).OrderBy(x => x.Code)
            .Select(x => new PurchaseItemOption(x.Id, x.Code, x.Name, x.UnitOfMeasure, x.Code + " - " + x.Name)).ToList();
        ItemBox.ItemsSource = _items;
        if (SupplierBox.Items.Count > 0) SupplierBox.SelectedIndex = 0;
        if (ItemBox.Items.Count > 0) ItemBox.SelectedIndex = 0;
        OrderDatePicker.SelectedDate = DateTime.Today;
        LinesGrid.ItemsSource = _lines;
        UpdateTotal();
    }

    public PurchaseOrderEditorWindow(PurchaseRequestDetail request) : this()
    {
        if (request.Status != "Approved")
            throw new InvalidOperationException("Only approved purchase requests can be converted.");
        _sourceRequestNumber = request.RequestNumber;
        OrderDatePicker.SelectedDate = DateTime.Today;
        ExpectedDatePicker.SelectedDate = request.RequiredByDate;
        NotesBox.Text = $"Created from purchase request {request.RequestNumber}";
        foreach (var line in request.Lines)
            _lines.Add(new PurchaseOrderDraftLine(line.ItemId, line.ItemCode, line.ItemName,
                line.Unit, line.RequestedQuantity, 0m));
        UpdateTotal();
        Title = "Convert Purchase Request to Purchase Order";
    }

    private void AddLine_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            if (ItemBox.SelectedItem is not PurchaseItemOption item) throw new InvalidOperationException("Select an item.");
            if (!decimal.TryParse(QuantityBox.Text, NumberStyles.Number, CultureInfo.CurrentCulture, out var qty) || qty <= 0)
                throw new InvalidOperationException("Enter a valid quantity greater than zero.");
            if (!decimal.TryParse(UnitCostBox.Text, NumberStyles.Number, CultureInfo.CurrentCulture, out var cost) || cost < 0)
                throw new InvalidOperationException("Enter a valid unit cost.");
            if (_lines.Any(x => x.ItemId == item.Id)) throw new InvalidOperationException("This item is already in the purchase order.");
            _lines.Add(new PurchaseOrderDraftLine(item.Id, item.Code, item.Name, item.Unit, qty, cost));
            QuantityBox.Clear(); UnitCostBox.Clear(); UpdateTotal();
        }
        catch (Exception ex) { MessageBox.Show(ex.Message, "Add purchase line", MessageBoxButton.OK, MessageBoxImage.Warning); }
    }

    private void UpdateTotal() => TotalText.Text = $"Lines: {_lines.Count}    Order Value: {_lines.Sum(x => x.LineValue):N2}";

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            if (SupplierBox.SelectedValue is not int supplierId) throw new InvalidOperationException("Select an active supplier.");
            if (_lines.Count == 0) throw new InvalidOperationException("Add at least one item.");
            var orderDate = OrderDatePicker.SelectedDate ?? DateTime.Today;
            var number = _sourceRequestNumber is null
                ? _service.CreateDraftPurchaseOrder(supplierId, orderDate, ExpectedDatePicker.SelectedDate,
                    _lines.Select(x => new PurchaseOrderLineInput(x.ItemId, x.Quantity, x.UnitCost)),
                    SupplierReferenceBox.Text, NotesBox.Text)
                : _service.ConvertApprovedRequestToPurchaseOrder(_sourceRequestNumber, supplierId, orderDate,
                    ExpectedDatePicker.SelectedDate,
                    _lines.Select(x => new PurchaseRequestCostInput(x.ItemId, x.UnitCost)),
                    SupplierReferenceBox.Text, NotesBox.Text);
            MessageBox.Show($"Purchase order {number} saved as Draft.", "UnitFlow360", MessageBoxButton.OK, MessageBoxImage.Information);
            DialogResult = true;
        }
        catch (Exception ex) { MessageBox.Show(ex.Message, "Unable to save purchase order", MessageBoxButton.OK, MessageBoxImage.Warning); }
    }

    private void Cancel_Click(object sender, RoutedEventArgs e) => DialogResult = false;
}