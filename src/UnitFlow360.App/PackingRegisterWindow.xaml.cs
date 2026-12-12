using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using UnitFlow360.Infrastructure.Services;

namespace UnitFlow360.App;

public partial class PackingRegisterWindow : Window
{
    private readonly PackingService _service = new();

    public PackingRegisterWindow()
    {
        InitializeComponent();
        LoadRows();
    }

    private void LoadRows()
    {
        var rows = _service.GetRegister(SearchBox.Text);
        RegisterGrid.ItemsSource = rows;
        SummaryText.Text = $"{rows.Count} packing document(s)    Total packed quantity: {rows.Sum(x => x.TotalQuantity):0.###}";
    }

    private void Search_TextChanged(object sender, TextChangedEventArgs e) => LoadRows();
    private void Refresh_Click(object sender, RoutedEventArgs e) => LoadRows();

    private void PrintPacking_Click(object sender, RoutedEventArgs e)
    {
        if (RegisterGrid.SelectedItem is not PackingRegisterRow selected)
        {
            MessageBox.Show("Select a packing document to preview its packing list.", "UnitFlow360",
                MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        try
        {
            var data = _service.GetPackingSlip(selected.PackingNumber);
            new PackingSlipWindow(data) { Owner = this }.ShowDialog();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Unable to open packing list",
                MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void Export_Click(object sender, RoutedEventArgs e)
    {
        var rows = _service.GetRegister(SearchBox.Text);
        var csv = CsvExportService.ToCsv(
            new[] { "Packing No.", "Packing Date", "Order No.", "Customer", "Lines", "Packed Quantity", "Status" },
            rows.Select(x => new[] { x.PackingNumber, x.PackingDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                x.OrderNumber, x.PartyName, x.LineCount.ToString(CultureInfo.InvariantCulture),
                x.TotalQuantity.ToString("0.###", CultureInfo.InvariantCulture), x.Status }));
        var dialog = new SaveFileDialog
        {
            Title = "Export packing register",
            Filter = "CSV files (*.csv)|*.csv",
            FileName = "UnitFlow360-Packing-Register.csv"
        };
        if (dialog.ShowDialog(this) != true) return;
        try
        {
            File.WriteAllText(dialog.FileName, csv, new System.Text.UTF8Encoding(true));
            MessageBox.Show("Packing register exported successfully.", "UnitFlow360",
                MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show("The report could not be saved. " + ex.Message, "Export failed",
                MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }
}
