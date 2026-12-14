using System.Globalization;
using System.IO;
using System.Windows;
using Microsoft.Win32;
using UnitFlow360.Infrastructure.Services;

namespace UnitFlow360.App;

public partial class ReplenishmentPlanningWindow : Window
{
    private readonly ReplenishmentPlanningService _service = new();

    public ReplenishmentPlanningWindow()
    {
        InitializeComponent();
        LoadReport();
    }

    private void LoadReport()
    {
        try
        {
            var report = _service.GetReport();
            PlanningGrid.ItemsSource = report.Rows;
            SummaryText.Text = $"{report.Summary.ActiveItemCount:N0} active items    " +
                $"{report.Summary.ReorderItems:N0} items requiring purchase    " +
                $"Suggested quantity: {report.Summary.TotalSuggestedQuantity:N3}    " +
                $"Open PO quantity: {report.Summary.TotalOpenPurchaseOrderQuantity:N3}";
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Unable to load replenishment plan",
                MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void Refresh_Click(object sender, RoutedEventArgs e) => LoadReport();

    private void Export_Click(object sender, RoutedEventArgs e)
    {
        var rows = PlanningGrid.ItemsSource as IEnumerable<ReplenishmentPlanningRow>
            ?? Array.Empty<ReplenishmentPlanningRow>();
        var csv = CsvExportService.ToCsv(
            new[] { "Item Code", "Item Name", "Category", "Unit", "On Hand", "Reserved",
                "Available", "Reorder Level", "Target Stock", "Open PO Quantity",
                "Projected Available", "Suggested Order Quantity", "Recommendation" },
            rows.Select(x => new string?[] { x.ItemCode, x.ItemName, x.Category, x.Unit,
                x.OnHand.ToString("0.###", CultureInfo.InvariantCulture),
                x.Reserved.ToString("0.###", CultureInfo.InvariantCulture),
                x.Available.ToString("0.###", CultureInfo.InvariantCulture),
                x.ReorderLevel.ToString("0.###", CultureInfo.InvariantCulture),
                x.TargetStockLevel.ToString("0.###", CultureInfo.InvariantCulture),
                x.OpenPurchaseOrderQuantity.ToString("0.###", CultureInfo.InvariantCulture),
                x.ProjectedAvailable.ToString("0.###", CultureInfo.InvariantCulture),
                x.SuggestedOrderQuantity.ToString("0.###", CultureInfo.InvariantCulture),
                x.Recommendation }));
        var dialog = new SaveFileDialog
        {
            Title = "Export replenishment plan",
            Filter = "CSV files (*.csv)|*.csv",
            DefaultExt = ".csv",
            AddExtension = true,
            FileName = "UnitFlow360-Replenishment-" + DateTime.Now.ToString("yyyyMMdd-HHmm", CultureInfo.InvariantCulture) + ".csv"
        };
        if (dialog.ShowDialog(this) != true) return;
        try
        {
            File.WriteAllText(dialog.FileName, csv, new System.Text.UTF8Encoding(true));
            MessageBox.Show("Replenishment plan exported successfully.", "UnitFlow360",
                MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show("The report could not be saved. " + ex.Message, "Export failed",
                MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void Close_Click(object sender, RoutedEventArgs e) => Close();
}
