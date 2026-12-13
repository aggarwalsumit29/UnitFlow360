using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;
using UnitFlow360.Infrastructure.Services;

namespace UnitFlow360.App;

public sealed class StocktakeCountRow : INotifyPropertyChanged
{
    private decimal? _countedQuantity;
    public int ItemId { get; init; }
    public string ItemCode { get; init; } = "";
    public string ItemName { get; init; } = "";
    public string UnitOfMeasure { get; init; } = "";
    public decimal SystemQuantity { get; init; }
    public decimal? CountedQuantity
    {
        get => _countedQuantity;
        set
        {
            if (_countedQuantity == value) return;
            _countedQuantity = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(Variance));
        }
    }
    public decimal? Variance => CountedQuantity.HasValue ? CountedQuantity.Value - SystemQuantity : null;
    public event PropertyChangedEventHandler? PropertyChanged;
    private void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
}

public partial class StocktakeWindow : Window
{
    private readonly InventoryService _service = new();
    private readonly ObservableCollection<StocktakeCountRow> _rows = new();
    private readonly Dictionary<int, decimal> _enteredCounts = new();
    private readonly Dictionary<int, decimal> _systemQuantities = new();

    public StocktakeWindow()
    {
        InitializeComponent();
        CountDatePicker.SelectedDate = DateTime.Today;
        StocktakeGrid.ItemsSource = _rows;
        LoadRows();
    }

    private void LoadRows()
    {
        foreach (var row in _rows)
        {
            if (row.CountedQuantity.HasValue) _enteredCounts[row.ItemId] = row.CountedQuantity.Value;
            _systemQuantities.TryAdd(row.ItemId, row.SystemQuantity);
        }
        _rows.Clear();
        var items = _service.GetStocktakeItems(SearchBox?.Text);
        foreach (var item in items)
        {
            _systemQuantities.TryAdd(item.ItemId, item.SystemQuantity);
            _rows.Add(new StocktakeCountRow
            {
                ItemId = item.ItemId,
                ItemCode = item.ItemCode,
                ItemName = item.ItemName,
                UnitOfMeasure = item.UnitOfMeasure,
                SystemQuantity = item.SystemQuantity,
                CountedQuantity = _enteredCounts.TryGetValue(item.ItemId, out var count) ? count : null
            });
        }
        StatusText.Text = $"{_rows.Count} item(s) shown; {_enteredCounts.Count} physical count(s) entered. Blank counts are excluded.";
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
        foreach (var row in _rows)
            if (row.CountedQuantity.HasValue) _enteredCounts[row.ItemId] = row.CountedQuantity.Value;
        var counts = _enteredCounts.Select(x => (ItemId: x.Key, CountedQuantity: x.Value)).ToList();
        if (counts.Count == 0)
        {
            MessageBox.Show("Enter a physical count for at least one item.", "UnitFlow360", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }
        var differences = _enteredCounts.Count(x => _systemQuantities.TryGetValue(x.Key, out var system)
            && x.Value != system);
        if (differences == 0)
        {
            MessageBox.Show("The entered physical counts match the current system quantities. No adjustment is required.",
                "UnitFlow360", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }
        if (MessageBox.Show($"Post the physical stocktake for {counts.Count} counted item(s), including {differences} difference(s)? All previously entered counts are included, even if hidden by the search filter. The system rechecks current stock before posting.",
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
