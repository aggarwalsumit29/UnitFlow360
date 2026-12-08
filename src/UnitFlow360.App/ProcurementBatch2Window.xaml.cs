using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using Microsoft.EntityFrameworkCore;
using UnitFlow360.Infrastructure.Data;
using UnitFlow360.Infrastructure.Services;

namespace UnitFlow360.App;

public sealed record ProcurementChoice(int Id, string Code, string Name)
{
    public string Display => $"{Code} - {Name}";
}
public sealed record RequestChoice(string RequestNumber, string Display);
public sealed class QuotationEntryLine
{
    public int PurchaseRequestLineId { get; init; }
    public string ItemCode { get; init; } = "";
    public string ItemName { get; init; } = "";
    public string Unit { get; init; } = "";
    public decimal Quantity { get; init; }
    public decimal UnitRate { get; set; }
    public decimal TaxPercent { get; set; }
}
public sealed class ReturnEntryLine
{
    public int DispatchLineId { get; init; }
    public string DispatchNumber { get; init; } = "";
    public string ItemCode { get; init; } = "";
    public string ItemName { get; init; } = "";
    public string Unit { get; init; } = "";
    public decimal Dispatched { get; init; }
    public decimal Returned { get; init; }
    public decimal Pending { get; init; }
    public decimal ReturnQuantity { get; set; }
    public string Disposition { get; set; } = "Restock";
}

public partial class ProcurementBatch2Window : Window
{
    private readonly ProcurementService _procurement = new();
    private readonly SupplierQuotationService _quotations = new();
    private readonly PartyMaterialReturnService _returns = new();
    private readonly ObservableCollection<QuotationEntryLine> _quoteLines = new();
    private readonly ObservableCollection<ReturnEntryLine> _returnLines = new();
    public IReadOnlyList<string> ReturnDispositionOptions { get; } = new[] { "Restock", "Quarantine", "Repair", "Reject", "Scrap" };

    public ProcurementBatch2Window()
    {
        InitializeComponent();
        QuotationLinesGrid.ItemsSource = _quoteLines;
        ReturnLinesGrid.ItemsSource = _returnLines;
        QuoteDatePicker.SelectedDate = DateTime.Today;
        PoDatePicker.SelectedDate = DateTime.Today;
        ReturnDatePicker.SelectedDate = DateTime.Today;
        LoadChoices();
        LoadReturns();
    }

    private void LoadChoices()
    {
        using var db = DatabaseBootstrapper.CreateDbContext();
        var requests = db.PurchaseRequests.AsNoTracking()
            .Where(x => x.Status == "Approved" && x.PurchaseOrderNumber == null)
            .OrderByDescending(x => x.RequestDate)
            .Select(x => new { x.RequestNumber, x.RequestDate }).ToList();
        RequestBox.ItemsSource = requests
            .Select(x => new RequestChoice(x.RequestNumber,
                x.RequestNumber + " - " + x.RequestDate.ToString("dd-MMM-yyyy"))).ToList();
        SupplierBox.ItemsSource = db.Suppliers.AsNoTracking().Where(x => x.IsActive)
            .OrderBy(x => x.Name).Select(x => new ProcurementChoice(x.Id, x.Code, x.Name)).ToList();
        PartyBox.ItemsSource = db.Parties.AsNoTracking().Where(x => x.IsActive)
            .OrderBy(x => x.Name).Select(x => new ProcurementChoice(x.Id, x.Code, x.Name)).ToList();
        if (RequestBox.Items.Count > 0) RequestBox.SelectedIndex = 0;
        if (SupplierBox.Items.Count > 0) SupplierBox.SelectedIndex = 0;
        if (PartyBox.Items.Count > 0) PartyBox.SelectedIndex = 0;
    }

    private void RequestBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        _quoteLines.Clear();
        ComparisonGrid.ItemsSource = null;
        if (RequestBox.SelectedItem is not RequestChoice selected) return;
        var request = _procurement.GetPurchaseRequest(selected.RequestNumber);
        if (request is null) return;
        foreach (var line in request.Lines)
            _quoteLines.Add(new QuotationEntryLine
            {
                PurchaseRequestLineId = line.Id, ItemCode = line.ItemCode, ItemName = line.ItemName,
                Unit = line.Unit, Quantity = line.RequestedQuantity
            });
        ExpectedDatePicker.SelectedDate = request.RequiredByDate;
    }

    private void SaveQuotation_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            CommitGrid(QuotationLinesGrid);
            if (RequestBox.SelectedItem is not RequestChoice request)
                throw new InvalidOperationException("Select an approved purchase request.");
            if (SupplierBox.SelectedItem is not ProcurementChoice supplier)
                throw new InvalidOperationException("Select a supplier.");
            var date = QuoteDatePicker.SelectedDate ?? DateTime.Today;
            var valid = ValidUntilPicker.SelectedDate;
            var lead = int.TryParse(LeadDaysBox.Text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var days)
                ? days : throw new InvalidOperationException("Enter valid delivery lead-time days.");
            var freight = ParseMoney(FreightBox.Text, "Freight");
            var other = ParseMoney(OtherChargesBox.Text, "Other charges");
            var inputs = _quoteLines.Select(x => new SupplierQuotationLineInput(x.PurchaseRequestLineId, x.UnitRate, x.TaxPercent)).ToList();
            if (inputs.Any(x => x.UnitRate <= 0))
                throw new InvalidOperationException("Enter a positive unit rate for every requested item.");
            var number = _quotations.SaveQuotation(request.RequestNumber, supplier.Id, date, valid, lead,
                freight, other, inputs, PaymentTermsBox.Text, QuoteNotesBox.Text);
            MessageBox.Show($"Quotation {number} saved.", "UnitFlow360", MessageBoxButton.OK, MessageBoxImage.Information);
            Compare_Click(sender, e);
        }
        catch (Exception ex) { App.ShowRecoverableError(ex, "Unable to save supplier quotation."); }
    }

    private void Compare_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            if (RequestBox.SelectedItem is not RequestChoice request)
                throw new InvalidOperationException("Select an approved purchase request.");
            ComparisonGrid.ItemsSource = _quotations.CompareQuotations(request.RequestNumber);
        }
        catch (Exception ex) { App.ShowRecoverableError(ex, "Unable to compare quotations."); }
    }

    private void SelectQuotation_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            if (ComparisonGrid.SelectedItem is not SupplierQuotationComparisonRow quote)
                throw new InvalidOperationException("Select a quotation from the comparison list.");
            var poDate = PoDatePicker.SelectedDate ?? DateTime.Today;
            var poNumber = _quotations.SelectQuotationAndCreatePurchaseOrder(
                quote.QuotationNumber, poDate, ExpectedDatePicker.SelectedDate);
            MessageBox.Show($"Purchase order {poNumber} created from quotation {quote.QuotationNumber}.",
                "UnitFlow360", MessageBoxButton.OK, MessageBoxImage.Information);
            LoadChoices();
            ComparisonGrid.ItemsSource = null;
        }
        catch (Exception ex) { App.ShowRecoverableError(ex, "Unable to create purchase order from quotation."); }
    }

    private void PartyBox_SelectionChanged(object sender, SelectionChangedEventArgs e) => LoadReturnableLines();

    private void LoadReturnableLines()
    {
        _returnLines.Clear();
        if (PartyBox.SelectedItem is not ProcurementChoice party) return;
        foreach (var line in _returns.GetReturnableLines(party.Id))
            _returnLines.Add(new ReturnEntryLine
            {
                DispatchLineId = line.DispatchLineId, DispatchNumber = line.DispatchNumber,
                ItemCode = line.ItemCode, ItemName = line.ItemName, Unit = line.Unit,
                Dispatched = line.Dispatched, Returned = line.Returned, Pending = line.Pending
            });
    }

    private void ReceiveReturn_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            CommitGrid(ReturnLinesGrid);
            if (PartyBox.SelectedItem is not ProcurementChoice party)
                throw new InvalidOperationException("Select a party.");
            var inputs = _returnLines.Where(x => x.ReturnQuantity > 0)
                .Select(x => new PartyReturnLineInput(x.DispatchLineId, x.ReturnQuantity, x.Disposition)).ToList();
            if (inputs.Count == 0) throw new InvalidOperationException("Enter a return quantity on at least one line.");
            var number = _returns.ReceiveReturn(party.Id, ReturnDatePicker.SelectedDate ?? DateTime.Today,
                inputs, ReturnReferenceBox.Text, ReturnNotesBox.Text);
            MessageBox.Show($"Party return {number} received. Restock items were added to usable stock; other dispositions were held out of usable stock.",
                "UnitFlow360", MessageBoxButton.OK, MessageBoxImage.Information);
            ReturnReferenceBox.Clear();
            ReturnNotesBox.Clear();
            LoadReturnableLines();
            LoadReturns();
        }
        catch (Exception ex) { App.ShowRecoverableError(ex, "Unable to receive party material return."); }
    }

    private void RefreshReturns_Click(object sender, RoutedEventArgs e)
    {
        LoadReturnableLines();
        LoadReturns();
    }

    private void LoadReturns() => ReturnsGrid.ItemsSource = _returns.GetReturns();

    private static void CommitGrid(DataGrid grid)
    {
        grid.CommitEdit(DataGridEditingUnit.Cell, true);
        grid.CommitEdit(DataGridEditingUnit.Row, true);
    }

    private static decimal ParseMoney(string value, string label)
        => decimal.TryParse(value, NumberStyles.Number, CultureInfo.InvariantCulture, out var amount) && amount >= 0
            ? amount : throw new InvalidOperationException($"Enter a valid non-negative {label.ToLowerInvariant()} amount.");
}