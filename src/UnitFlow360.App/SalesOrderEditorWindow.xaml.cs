using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using UnitFlow360.Core.Entities;
using UnitFlow360.Infrastructure.Services;

namespace UnitFlow360.App;

public sealed class SalesOrderEditLine
{
    public int ItemId { get; init; }
    public string ItemCode { get; init; } = "";
    public string ItemName { get; init; } = "";
    public string Unit { get; init; } = "";
    public decimal Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal DiscountPercent { get; set; }
    public decimal GrossAmount => Quantity * UnitPrice;
    public decimal DiscountAmount => GrossAmount * DiscountPercent / 100m;
    public decimal NetAmount => GrossAmount - DiscountAmount;
}

public partial class SalesOrderEditorWindow : Window
{
    private readonly SalesOrderService _service = new();
    private readonly SalesOrder? _existing;
    private readonly bool _isAmendment;
    private readonly ObservableCollection<SalesOrderEditLine> _lines = new();
    private IReadOnlyList<SalesOrderItemOption> _items = Array.Empty<SalesOrderItemOption>();
    private IReadOnlyList<SalesOrderPartyOption> _parties = Array.Empty<SalesOrderPartyOption>();

    public SalesOrderEditorWindow(SalesOrder? existing = null, bool isAmendment = false)
    {
        InitializeComponent();
        _existing = existing;
        _isAmendment = isAmendment;
        HeadingText.Text = existing is null ? "New Sales Order" : (isAmendment ? "Amend Confirmed Order - " : "Edit Draft - ") + existing.OrderNumber;
        SaveOrderButton.Content = isAmendment ? "Save Amendment" : "Save Draft";
        _parties = _service.GetActiveParties();
        _items = _service.GetActiveItems();
        PartyBox.ItemsSource = _parties;
        ItemBox.ItemsSource = _items;
        LinesGrid.ItemsSource = _lines;
        OrderDatePicker.SelectedDate = existing?.OrderDate ?? DateTime.Today;
        RequiredByPicker.SelectedDate = existing?.RequiredByDate;
        NotesBox.Text = existing?.Notes ?? "";
        if (existing is not null)
        {
            PartyBox.SelectedValue = existing.PartyId;
            foreach (var line in existing.Lines)
            {
                var item = _items.FirstOrDefault(x => x.Id == line.ItemId);
                _lines.Add(new SalesOrderEditLine { ItemId = line.ItemId, ItemCode = line.ItemCodeSnapshot,
                    ItemName = line.ItemNameSnapshot, Unit = line.UnitOfMeasureSnapshot, Quantity = line.Quantity,
                    UnitPrice = line.UnitPrice, DiscountPercent = line.DiscountPercent });
            }
        }
        else if (PartyBox.Items.Count > 0) PartyBox.SelectedIndex = 0;
        if (ItemBox.Items.Count > 0) ItemBox.SelectedIndex = 0;
        UpdateTotals();
    }

    private void Party_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (PartyBox.SelectedItem is SalesOrderPartyOption party)
        {
            if (_existing is null)
                DiscountBox.Text = party.DefaultDiscountPercent.ToString("0.##", CultureInfo.CurrentCulture);
            CommercialTermsText.Text = string.IsNullOrWhiteSpace(party.PriceListName)
                ? "Default discount: " + party.DefaultDiscountPercent.ToString("0.##") + "%. No price list is assigned; enter item prices manually."
                : "Price list: " + party.PriceListName + "    Default discount: " + party.DefaultDiscountPercent.ToString("0.##") + "%.";
        }
        ApplyPriceListPrice();
    }

    private void Item_SelectionChanged(object sender, SelectionChangedEventArgs e) => ApplyPriceListPrice();

    private void ApplyPriceListPrice()
    {
        if (_existing is not null)
        {
            CommercialTermsText.Text = "Existing order: saved item prices and discounts are retained. Change them only by editing the selected line.";
            return;
        }

        if (PartyBox.SelectedItem is not SalesOrderPartyOption party || ItemBox.SelectedValue is not int itemId)
            return;

        if (string.IsNullOrWhiteSpace(party.PriceListName))
        {
            UnitPriceBox.Text = "0";
            CommercialTermsText.Text = "No price list assigned. Default discount "
                + party.DefaultDiscountPercent.ToString("0.##") + "%; enter the unit price manually.";
            return;
        }

        var price = _service.GetPriceListPrice(party.Id, itemId);
        if (price.HasValue)
        {
            UnitPriceBox.Text = price.Value.ToString("0.00", CultureInfo.CurrentCulture);
            CommercialTermsText.Text = "Price list: " + party.PriceListName + ". Unit price loaded: "
                + price.Value.ToString("0.00") + ". Default discount: "
                + party.DefaultDiscountPercent.ToString("0.##") + "%.";
        }
        else
        {
            UnitPriceBox.Text = "0";
            CommercialTermsText.Text = "No price is configured for this item in '" + party.PriceListName
                + "'. Enter the unit price manually; default discount is "
                + party.DefaultDiscountPercent.ToString("0.##") + "%.";
        }
    }

    private void AddLine_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            if (ItemBox.SelectedItem is not SalesOrderItemOption item) throw new InvalidOperationException("Select an active item.");
            if (!decimal.TryParse(QuantityBox.Text, NumberStyles.Number, CultureInfo.CurrentCulture, out var quantity) || quantity <= 0 || decimal.Round(quantity, 3) != quantity)
                throw new InvalidOperationException("Enter a quantity greater than zero with up to 3 decimal places.");
            if (!decimal.TryParse(UnitPriceBox.Text, NumberStyles.Number, CultureInfo.CurrentCulture, out var price) || price < 0 || decimal.Round(price, 2) != price)
                throw new InvalidOperationException("Enter a valid unit price with up to 2 decimal places.");
            if (!decimal.TryParse(DiscountBox.Text, NumberStyles.Number, CultureInfo.CurrentCulture, out var discount) || discount is < 0 or > 100 || decimal.Round(discount, 2) != discount)
                throw new InvalidOperationException("Discount must be between 0 and 100 percent.");
            var selected = LinesGrid.SelectedItem as SalesOrderEditLine;
            var existing = selected is not null && selected.ItemId == item.Id ? selected : _lines.FirstOrDefault(x => x.ItemId == item.Id);
            if (existing is not null)
            {
                existing.Quantity = quantity; existing.UnitPrice = price; existing.DiscountPercent = discount;
            }
            else _lines.Add(new SalesOrderEditLine { ItemId = item.Id, ItemCode = item.Code, ItemName = item.Name, Unit = item.UnitOfMeasure, Quantity = quantity, UnitPrice = price, DiscountPercent = discount });
            LinesGrid.Items.Refresh();
            UpdateTotals();
        }
        catch (Exception ex) { MessageBox.Show(ex.Message, "Order line validation", MessageBoxButton.OK, MessageBoxImage.Warning); }
    }

    private void RemoveLine_Click(object sender, RoutedEventArgs e)
    {
        if (LinesGrid.SelectedItem is not SalesOrderEditLine line) { MessageBox.Show("Select an order line to remove.", "UnitFlow360", MessageBoxButton.OK, MessageBoxImage.Information); return; }
        _lines.Remove(line);
        UpdateTotals();
    }

    private void LinesGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (LinesGrid.SelectedItem is not SalesOrderEditLine line) return;
        ItemBox.SelectedValue = line.ItemId;
        QuantityBox.Text = line.Quantity.ToString("0.###", CultureInfo.CurrentCulture);
        UnitPriceBox.Text = line.UnitPrice.ToString("0.00", CultureInfo.CurrentCulture);
        DiscountBox.Text = line.DiscountPercent.ToString("0.##", CultureInfo.CurrentCulture);
    }

    private void UpdateTotals()
    {
        var gross = _lines.Sum(x => x.GrossAmount);
        var discount = _lines.Sum(x => x.DiscountAmount);
        var net = _lines.Sum(x => x.NetAmount);
        TotalsText.Text = $"Lines: {_lines.Count}    Qty: {_lines.Sum(x => x.Quantity):0.###}    Gross: {gross:0.00}    Discount: {discount:0.00}    Net: {net:0.00}";
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            if (PartyBox.SelectedValue is not int partyId) throw new InvalidOperationException("Select an active customer.");
            if (OrderDatePicker.SelectedDate is not DateTime orderDate) throw new InvalidOperationException("Select an order date.");
            if (RequiredByPicker.SelectedDate is DateTime due && due.Date < orderDate.Date) throw new InvalidOperationException("Required-by date cannot be earlier than order date.");
            if (_lines.Count == 0) throw new InvalidOperationException("Add at least one item to the order.");
            var lines = _lines.Select(x => new SalesOrderLine { ItemId = x.ItemId, Quantity = x.Quantity, UnitPrice = x.UnitPrice, DiscountPercent = x.DiscountPercent }).ToList();
            if (_existing is null) _service.CreateDraft(partyId, orderDate, RequiredByPicker.SelectedDate, NotesBox.Text, lines);
            else if (_isAmendment) _service.AmendConfirmed(_existing.OrderNumber, partyId, orderDate, RequiredByPicker.SelectedDate, NotesBox.Text, lines);
            else _service.UpdateDraft(_existing.OrderNumber, partyId, orderDate, RequiredByPicker.SelectedDate, NotesBox.Text, lines);
            DialogResult = true;
        }
        catch (Exception ex) { MessageBox.Show(ex.Message, "Unable to save sales order", MessageBoxButton.OK, MessageBoxImage.Warning); }
    }
}