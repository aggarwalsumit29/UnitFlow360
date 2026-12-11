using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using UnitFlow360.Infrastructure.Services;

namespace UnitFlow360.App;

public sealed class StocktakeCountRow
{
    public int ItemId { get; init; }
    public string ItemCode { get; init; } = "";
    public string ItemName { get; init; } = "";
    public string UnitOfMeasure { get; init; } = "";
    public decimal SystemQuantity { get; init; }
    public decimal? CountedQuantity { get; set; }
    public decimal? Variance => CountedQuantity.HasValue ? CountedQuantity.Value - SystemQuantity : null;
}

public partial class StocktakeWindow : Window
{
    private readonly InventoryService _service = new();
    private readonly ObservableCollection<StocktakeCountRow> _rows = new();

    public StocktakeWindow()
    {
        InitializeComponent();
        CountDatePicker.SelectedDate = DateTime.Today;
        StocktakeGrid.ItemsSource = _rows;
        LoadRows();
    }

    private void LoadRows()
    {
        var existingCounts = _rows.Where(x => x.CountedQuantity.HasValue)
            .ToDictionary(x => x.ItemId, x => x.CountedQuantity);
        _rows.Clear();
        foreach (var item in _service.GetStocktakeItems(SearchBox?.Text))
            _rows.Add(new StocktakeCountRow
            {
                ItemId = item.ItemId,
                ItemCode = item.ItemCode,
                ItemName = item.ItemName,
                UnitOfMeasure = item.UnitOfMeasure,
                SystemQuantity = item.SystemQuantity,
                CountedQuantity = existingCounts.GetValueOrDefault(item.ItemId)
            });
        StatusText.Text = $"{_rows.Count} active item(s). Enter physical counts for checked items only.";
    }

    private void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (StocktakeGrid is not null) LoadRows();
    }

    private void Refresh_Click(object sender, RoutedEventArgs e) => LoadRows();

    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
    }

    private void PostStocktake_Click(object sender, RoutedEventArgs e)
    {
        StocktakeGrid.CommitEdit(DataGridEditingUnit.Cell, true);
        StocktakeGrid.CommitEdit(DataGridEditingUnit.Row, true);
        if (CountDatePicker.SelectedDate is not DateTime countDate)
        {
            MessageBox.Show("Select the physical count date.", "UnitFlow360", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        var counts = _rows.Where(x => x.CountedQuantity.HasValue)
            .Select(x => (x.ItemId, x.CountedQuantity!.Value)).ToList();
        if (counts.Count == 0)
        {
            MessageBox.Show("Enter a physical count for at least one item.", "UnitFlow360", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }
        var differences = _rows.Count(x => x.Variance.HasValue && x.Variance.Value != 0m);
        if (differences == 0)
        {
            MessageBox.Show("The entered physical counts match the current system quantities. No adjustment is required.",
                "UnitFlow360", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }
        if (MessageBox.Show($"Post the physical stocktake for {counts.Count} counted item(s), including {differences} difference(s)? This will update the stock ledger and cannot be silently edited later.",
                "Confirm stocktake", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes)
            return;
        try
        {
            var document = _service.PostStocktake(counts, countDate);
            MessageBox.Show($"Stocktake posted successfully.\nDocument: {document}\nItems adjusted: {differences}",
                "UnitFlow360", MessageBoxButton.OK, MessageBoxImage.Information);
            DialogResult = true;
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Unable to post stocktake", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }
}
