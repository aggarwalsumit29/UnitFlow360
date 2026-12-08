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
    private readonly ObservableCollection<PurchaseRequestDraftLine> _lines = new();

    public PurchaseRequestEditorWindow()
    {
        InitializeComponent();
        using var db = DatabaseBootstrapper.CreateDbContext();
        ItemBox.ItemsSource = db.Items.AsNoTracking().Where(x => x.IsActive).OrderBy(x => x.Code)
            .Select(x => new PurchaseItemOption(x.Id, x.Code, x.Name, x.UnitOfMeasure, x.Code + " - " + x.Name)).ToList();
        if (ItemBox.Items.Count > 0) ItemBox.SelectedIndex = 0;
        RequestDatePicker.SelectedDate = DateTime.Today;
        LinesGrid.ItemsSource = _lines;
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
        catch (Exception ex) { MessageBox.Show(ex.Message, "Add request line", MessageBoxButton.OK, MessageBoxImage.Warning); }
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            if (_lines.Count == 0) throw new InvalidOperationException("Add at least one item.");
            var number = _service.CreatePurchaseRequest(RequestDatePicker.SelectedDate ?? DateTime.Today,
                RequiredByPicker.SelectedDate,
                _lines.Select(x => new PurchaseRequestLineInput(x.ItemId, x.Quantity, x.Purpose)), NotesBox.Text);
            MessageBox.Show($"Purchase request {number} saved as Draft.", "UnitFlow360",
                MessageBoxButton.OK, MessageBoxImage.Information);
            DialogResult = true;
        }
        catch (Exception ex) { App.ShowRecoverableError(ex, "Unable to save purchase request."); }
    }

    private void Cancel_Click(object sender, RoutedEventArgs e) => DialogResult = false;
}