using System.Windows;
using UnitFlow360.Infrastructure.Services;

namespace UnitFlow360.App;

public sealed record DispatchDeliveryHistoryViewRow(string UpdatedAtLocal, string Status, string ReceivedBy, string Notes);

public partial class DispatchDeliveryWindow : Window
{
    private readonly DispatchService _service;
    private readonly string _dispatchNumber;

    public DispatchDeliveryWindow(DispatchService service, string dispatchNumber)
    {
        InitializeComponent();
        _service = service;
        _dispatchNumber = dispatchNumber;
        HeadingText.Text = $"Delivery Tracking — {dispatchNumber}";
        StatusBox.SelectedIndex = 0;
        LoadHistory();
    }

    private void LoadHistory()
    {
        HistoryGrid.ItemsSource = _service.GetDeliveryHistory(_dispatchNumber)
            .Select(x => new DispatchDeliveryHistoryViewRow(
                DateTime.SpecifyKind(x.UpdatedAtUtc, DateTimeKind.Utc).ToLocalTime().ToString("dd-MMM-yyyy HH:mm"),
                x.Status, x.ReceivedBy, x.Notes)).ToList();
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        var status = (StatusBox.SelectedItem as System.Windows.Controls.ComboBoxItem)?.Content?.ToString();
        if (string.IsNullOrWhiteSpace(status))
        {
            MessageBox.Show("Select a delivery status.", "UnitFlow360", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        try
        {
            _service.UpdateDeliveryStatus(_dispatchNumber, status, ReceivedByBox.Text, NotesBox.Text);
            NotesBox.Clear();
            LoadHistory();
            MessageBox.Show("Delivery status updated successfully.", "UnitFlow360",
                MessageBoxButton.OK, MessageBoxImage.Information);
            DialogResult = true;
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Unable to update delivery status",
                MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }
}