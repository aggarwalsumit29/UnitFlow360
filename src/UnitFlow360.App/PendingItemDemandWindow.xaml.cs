using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using UnitFlow360.Infrastructure.Services;

namespace UnitFlow360.App;

public partial class PendingItemDemandWindow : Window
{
    private readonly SalesOrderService _service = new();

    public PendingItemDemandWindow()
    {
        InitializeComponent();
        LoadRows();
    }

    private void LoadRows()
    {
        var rows = _service.GetPendingItemDemand(SearchBox?.Text);
        DemandGrid.ItemsSource = rows;
        SummaryText.Text = $"Items with pending demand: {rows.Count}    Total pending quantity: {rows.Sum(x => x.PendingQuantity):0.###}";
    }

    private void Search_TextChanged(object sender, TextChangedEventArgs e) => LoadRows();
    private void Refresh_Click(object sender, RoutedEventArgs e) => LoadRows();

    private void Export_Click(object sender, RoutedEventArgs e)
    {
        var rows = _service.GetPendingItemDemand(SearchBox.Text);
        var csv = CsvExportService.ToCsv(
            new[] { "Item Code", "Item Name", "Unit", "Ordered Qty", "Dispatched Qty", "Pending Qty", "Open Orders" },
            rows.Select(x => new[] { x.ItemCode, x.ItemName, x.Unit,
                x.OrderedQuantity.ToString("0.###", CultureInfo.InvariantCulture),
                x.DispatchedQuantity.ToString("0.###", CultureInfo.InvariantCulture),
                x.PendingQuantity.ToString("0.###", CultureInfo.InvariantCulture),
                x.OpenOrderCount.ToString(CultureInfo.InvariantCulture) }));
        var dialog = new SaveFileDialog { Title = "Export pending item demand", Filter = "CSV file (*.csv)|*.csv", FileName = "UnitFlow360-Pending-Item-Demand.csv" };
        if (dialog.ShowDialog(this) != true) return;
        try
        {
            File.WriteAllText(dialog.FileName, csv, new System.Text.UTF8Encoding(true));
            MessageBox.Show("Pending item demand exported successfully.", "UnitFlow360", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show("The report could not be saved. " + ex.Message, "Export failed", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void Close_Click(object sender, RoutedEventArgs e) => Close();
}