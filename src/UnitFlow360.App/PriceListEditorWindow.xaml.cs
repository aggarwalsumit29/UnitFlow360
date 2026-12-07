using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using UnitFlow360.Infrastructure.Services;

namespace UnitFlow360.App;

public partial class PriceListEditorWindow : Window
{
    private readonly PriceListService _service = new();
    public string? SelectedPriceListName => string.IsNullOrWhiteSpace(PriceListNameBox.Text)
        ? null : PriceListNameBox.Text.Trim();

    public PriceListEditorWindow(string? initialPriceListName = null)
    {
        InitializeComponent();
        ItemBox.ItemsSource = _service.GetActiveItems();
        var names = _service.GetPriceListNames().ToList();
        if (!string.IsNullOrWhiteSpace(initialPriceListName)
            && !names.Contains(initialPriceListName.Trim(), StringComparer.OrdinalIgnoreCase))
            names.Add(initialPriceListName.Trim());
        PriceListNameBox.ItemsSource = names.OrderBy(x => x).ToList();
        PriceListNameBox.Text = initialPriceListName?.Trim() ?? string.Empty;
        if (ItemBox.Items.Count > 0) ItemBox.SelectedIndex = 0;
        LoadEntries();
    }

    private void PriceList_SelectionChanged(object sender, SelectionChangedEventArgs e) => LoadEntries();

    private void LoadEntries()
    {
        if (EntriesGrid is null) return;
        EntriesGrid.ItemsSource = _service.GetEntries(PriceListNameBox.Text);
    }

    private void SaveEntry_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            if (ItemBox.SelectedValue is not int itemId)
                throw new InvalidOperationException("Select an active item.");
            if (!decimal.TryParse(PriceBox.Text, NumberStyles.Number, CultureInfo.CurrentCulture, out var price))
                throw new InvalidOperationException("Enter a valid unit price.");
            _service.SaveEntry(PriceListNameBox.Text, itemId, price);
            PriceListNameBox.ItemsSource = _service.GetPriceListNames();
            PriceListNameBox.Text = SelectedPriceListName;
            LoadEntries();
            MessageBox.Show("Price saved. New sales orders for customers using this list will pick up this price.",
                "Price list", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Unable to save price", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void EntriesGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (EntriesGrid.SelectedItem is not PriceListEntryRow row) return;
        ItemBox.SelectedValue = row.ItemId;
        PriceBox.Text = row.UnitPrice.ToString("0.00", CultureInfo.CurrentCulture);
    }

    private void DeleteEntry_Click(object sender, RoutedEventArgs e)
    {
        if (EntriesGrid.SelectedItem is not PriceListEntryRow row)
        {
            MessageBox.Show("Select a price list entry first.", "Price list", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }
        if (MessageBox.Show($"Remove {row.ItemCode} from price list '{SelectedPriceListName}'?",
            "Confirm removal", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
            return;
        try
        {
            _service.DeleteEntry(row.Id);
            LoadEntries();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Unable to remove price", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void Close_Click(object sender, RoutedEventArgs e) => DialogResult = true;
}