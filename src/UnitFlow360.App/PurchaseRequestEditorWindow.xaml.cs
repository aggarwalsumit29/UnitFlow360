using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows;
using Microsoft.EntityFrameworkCore;
using UnitFlow360.Infrastructure.Data;
using UnitFlow360.Infrastructure.Services;

namespace UnitFlow360.App;

public sealed record PurchaseRequestDraftLine(int ItemId, string ItemCode, string ItemName, string Unit, decimal Quantity, string? Purpose);

public partial class PurchaseRequestEditorWindow : Window
{
    private readonly ProcurementService _service = new();
    private readonly PurchaseRequestDraftService _draftService = new();
    private readonly ObservableCollection<PurchaseRequestDraftLine> _lines = new();
    private readonly string? _requestNumber;

    public PurchaseRequestEditorWindow()
    {
        InitializeComponent();
        LoadItems();
        RequestDatePicker.SelectedDate = DateTime.Today;
        LinesGrid.ItemsSource = _lines;
    }

    public PurchaseRequestEditorWindow(PurchaseRequestDetail request) : this()
    {
        if (request.Status != "Draft")
            throw new InvalidOperationException("Only draft purchase requests can be edited.");
        _requestNumber = request.RequestNumber;
        Title = "Edit Purchase Request " + request.RequestNumber;
        RequestHeading.Text = "Edit Purchase Request";
        SaveButton.Content = "Save Changes";
        RequestDatePicker.SelectedDate = request.RequestDate;
        RequiredByPicker.SelectedDate = request.RequiredByDate;
        NotesBox.Text = request.Notes ?? string.Empty;
        foreach (var line in request.Lines)
            _lines.Add(new PurchaseRequestDraftLine(line.ItemId, line.ItemCode, line.ItemName,
                line.Unit, line.RequestedQuantity, line.Purpose));
    }

    private void LoadItems()
    {
        using var db = DatabaseBootstrapper.CreateDbContext();
        ItemBox.ItemsSource = db.Items.AsNoTracking().Where(x => x.IsActive).OrderBy(x => x.Code)
            .Select(x => new PurchaseItemOption(x.Id, x.Code, x.Name, x.UnitOfMeasure, x.Code + " - " + x.Name)).ToList();
        if (ItemBox.Items.Count > 0) ItemBox.SelectedIndex = 0;
    }

    private void AddLine_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            if (ItemBox.SelectedItem is not PurchaseItemOption item) throw new InvalidOperationException("Select an item.");
            if (!decimal.TryParse(QuantityBox.Text, NumberStyles.Number, CultureInfo.CurrentCulture, out var qty)
                || qty <= 0 || decimal.Round(qty, 3) != qty)
                throw new InvalidOperationException("Enter a positive quantity with at most 3 decimal places.");
            if (_lines.Any(x => x.ItemId == item.Id)) throw new InvalidOperationException("This item is already in the request.");
            _lines.Add(new PurchaseRequestDraftLine(item.Id, item.Code, item.Name, item.Unit, qty,
                string.IsNullOrWhiteSpace(PurposeBox.Text) ? null : PurposeBox.Text.Trim()));
            QuantityBox.Clear(); PurposeBox.Clear();
        }
        catch (Exception ex) { MessageBox.Show(ex.Message, "Purchase request line", MessageBoxButton.OK, MessageBoxImage.Warning); }
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            if (_lines.Count == 0) throw new InvalidOperationException("Add at least one item.");
            var lines = _lines.Select(x => new PurchaseRequestLineInput(x.ItemId, x.Quantity, x.Purpose)).ToList();
            if (_requestNumber is null)
            {
                var number = _service.CreatePurchaseRequest(RequestDatePicker.SelectedDate ?? DateTime.Today,
                    RequiredByPicker.SelectedDate, lines, NotesBox.Text);
                MessageBox.Show($"Purchase request {number} saved as Draft.", "UnitFlow360",
                    MessageBoxButton.OK, MessageBoxImage.Information);
            }
            else
            {
                _draftService.UpdateDraft(_requestNumber, RequestDatePicker.SelectedDate ?? DateTime.Today,
                    RequiredByPicker.SelectedDate, lines, NotesBox.Text);
                MessageBox.Show($"Purchase request {_requestNumber} updated.", "UnitFlow360",
                    MessageBoxButton.OK, MessageBoxImage.Information);
            }
            DialogResult = true;
        }
        catch (Exception ex) { App.ShowRecoverableError(ex, "Unable to save purchase request."); }
    }

    private void Cancel_Click(object sender, RoutedEventArgs e) => DialogResult = false;
}