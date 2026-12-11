using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using UnitFlow360.Infrastructure.Services;

namespace UnitFlow360.App;

public sealed class PackingLineView
{
    public int SalesOrderLineId { get; init; }
    public string ItemCode { get; init; } = "";
    public string ItemName { get; init; } = "";
    public string Unit { get; init; } = "";
    public decimal Ordered { get; init; }
    public decimal Dispatched { get; init; }
    public decimal PackedAvailable { get; init; }
    public decimal RemainingToPack { get; init; }
    public decimal PackNow { get; set; }
}

public partial class PackingWindow : Window
{
    private readonly PackingService _service = new();
    private readonly ObservableCollection<PackingLineView> _lines = new();

    public PackingWindow()
    {
        InitializeComponent();
        PackingDatePicker.SelectedDate = DateTime.Today;
        LinesGrid.ItemsSource = _lines;
        LoadOrders();
    }

    private void LoadOrders(string? preserveOrder = null)
    {
        var selected = preserveOrder ?? OrderBox.SelectedValue as string;
        OrderBox.ItemsSource = _service.GetPackableOrders(SearchBox.Text);
        if (!string.IsNullOrWhiteSpace(selected)
            && OrderBox.Items.Cast<PackableOrderRow>().Any(x => x.OrderNumber == selected))
            OrderBox.SelectedValue = selected;
        else if (OrderBox.Items.Count > 0)
            OrderBox.SelectedIndex = 0;
        else
            _lines.Clear();
        UpdateSummary();
    }

    private void LoadLines()
    {
        _lines.Clear();
        if (OrderBox.SelectedValue is not string orderNumber) { UpdateSummary(); return; }
        foreach (var row in _service.GetPackableLines(orderNumber))
            _lines.Add(new PackingLineView
            {
                SalesOrderLineId = row.SalesOrderLineId,
                ItemCode = row.ItemCode,
                ItemName = row.ItemName,
                Unit = row.Unit,
                Ordered = row.Ordered,
                Dispatched = row.Dispatched,
                PackedAvailable = row.PackedAvailable,
                RemainingToPack = row.RemainingToPack
            });
        UpdateSummary();
    }

    private void Search_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (OrderBox is not null) LoadOrders();
    }

    private void Order_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (LinesGrid is not null) LoadLines();
    }

    private void Refresh_Click(object sender, RoutedEventArgs e) => LoadOrders();
    private void Register_Click(object sender, RoutedEventArgs e)
        => new PackingRegisterWindow { Owner = this }.ShowDialog();


    private void LinesGrid_CellEditEnding(object sender, DataGridCellEditEndingEventArgs e)
        => Dispatcher.BeginInvoke(new Action(UpdateSummary));

    private void UpdateSummary()
    {
        var count = _lines.Count(x => x.PackNow > 0);
        var qty = _lines.Sum(x => x.PackNow);
        SummaryText.Text = $"Lines available: {_lines.Count}    Selected lines: {count}    Packing quantity: {qty:0.###}";
    }

    private void Post_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            LinesGrid.CommitEdit(DataGridEditingUnit.Cell, true);
            LinesGrid.CommitEdit(DataGridEditingUnit.Row, true);
            if (OrderBox.SelectedValue is not string orderNumber)
                throw new InvalidOperationException("Select an open customer order.");
            if (PackingDatePicker.SelectedDate is not DateTime date)
                throw new InvalidOperationException("Select a packing date.");
            var requests = _lines.Where(x => x.PackNow != 0)
                .Select(x => new PackingLineRequest(x.SalesOrderLineId, x.PackNow)).ToList();
            var number = _service.CreatePacking(orderNumber, date, requests, NotesBox.Text);
            MessageBox.Show($"Packing document {number} posted successfully.", "UnitFlow360",
                MessageBoxButton.OK, MessageBoxImage.Information);
            LoadOrders();
            if (OrderBox.Items.Count == 0) DialogResult = true;
            else LoadLines();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Unable to post packing", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }
}
