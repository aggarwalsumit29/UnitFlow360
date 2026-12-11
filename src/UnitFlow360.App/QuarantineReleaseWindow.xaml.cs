using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using UnitFlow360.Infrastructure.Services;

namespace UnitFlow360.App;

public sealed class QuarantineReleaseEntry
{
    public int ItemId { get; init; }
    public string ItemCode { get; init; } = "";
    public string ItemName { get; init; } = "";
    public string UnitOfMeasure { get; init; } = "";
    public decimal QuarantinedQuantity { get; init; }
    public decimal ReleaseQuantity { get; set; }
}

public partial class QuarantineReleaseWindow : Window
{
    private readonly InventoryService _service = new();
    private readonly ObservableCollection<QuarantineReleaseEntry> _rows = new();

    public QuarantineReleaseWindow()
    {
        InitializeComponent();
        QuarantineGrid.ItemsSource = _rows;
        LoadRows();
    }

    private void LoadRows()
    {
        _rows.Clear();
        foreach (var row in _service.GetQuarantinedBalances(SearchBox?.Text))
            _rows.Add(new QuarantineReleaseEntry
            {
                ItemId = row.ItemId, ItemCode = row.ItemCode, ItemName = row.ItemName,
                UnitOfMeasure = row.UnitOfMeasure, QuarantinedQuantity = row.QuarantinedQuantity
            });
        var total = _rows.Sum(x => x.QuarantinedQuantity);
        SummaryText.Text = $"Items in quarantine: {_rows.Count}    Total quarantined: {total:0.###}";
    }

    private void Search_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (QuarantineGrid is not null) LoadRows();
    }

    private void Refresh_Click(object sender, RoutedEventArgs e) => LoadRows();

    private void Release_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            QuarantineGrid.CommitEdit(DataGridEditingUnit.Cell, true);
            QuarantineGrid.CommitEdit(DataGridEditingUnit.Row, true);
            var entries = _rows.Where(x => x.ReleaseQuantity > 0)
                .Select(x => (x.ItemId, x.ReleaseQuantity)).ToList();
            if (entries.Count == 0)
                throw new InvalidOperationException("Enter a release quantity for at least one item.");
            var total = entries.Sum(x => x.ReleaseQuantity);
            if (MessageBox.Show($"Release {total:0.###} total quantity from quarantine into usable inventory?",
                "Confirm quarantine release", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
                return;
            var number = _service.ReleaseQuarantinedStock(DateTime.Today, entries,
                "Inspection clearance", "Approved after inspection; transferred from quarantine to usable stock.");
            MessageBox.Show($"Quarantine release {number} posted successfully. Usable inventory has been updated.",
                "UnitFlow360", MessageBoxButton.OK, MessageBoxImage.Information);
            LoadRows();
            DialogResult = true;
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Unable to release quarantined stock",
                MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }
}
