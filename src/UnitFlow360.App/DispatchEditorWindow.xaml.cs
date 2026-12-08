using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using UnitFlow360.Infrastructure.Services;

namespace UnitFlow360.App;

public partial class DispatchEditorWindow : Window
{
    private readonly DispatchService _service = new();
    private readonly ObservableCollection<ConsolidatedDispatchLine> _lines = new();
    private IReadOnlyList<DispatchPartyOption> _parties = Array.Empty<DispatchPartyOption>();

    public DispatchEditorWindow()
    {
        InitializeComponent();
        _parties = _service.GetDispatchableParties();
        PartyBox.ItemsSource = _parties;
        LinesGrid.ItemsSource = _lines;
        DispatchDatePicker.SelectedDate = DateTime.Today;
        if (PartyBox.Items.Count > 0) PartyBox.SelectedIndex = 0;
        UpdateSummary();
    }

    private void Party_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (PartyBox.SelectedItem is not DispatchPartyOption party) return;
        TransporterBox.Text = party.TransporterName ?? "";
        LoadLines();
    }

    private void Reload_Click(object sender, RoutedEventArgs e) => LoadLines();

    private void OrderSearch_TextChanged(object sender, TextChangedEventArgs e) => LoadLines();

    private void LinesGrid_CellEditEnding(object sender, DataGridCellEditEndingEventArgs e)
        => Dispatcher.BeginInvoke(new Action(UpdateSummary));

    private void LoadLines()
    {
        _lines.Clear();
        if (PartyBox.SelectedValue is not int partyId) { UpdateSummary(); return; }
        foreach (var line in _service.GetPendingLinesForParty(partyId, OrderSearchBox.Text))
            _lines.Add(line);
        UpdateSummary();
    }

    private void UpdateSummary()
    {
        var count = _lines.Count(x => x.DispatchNow > 0);
        var quantity = _lines.Sum(x => x.DispatchNow);
        SummaryText.Text = $"Pending lines: {_lines.Count}    Selected lines: {count}    Dispatch quantity: {quantity:0.###}";
    }

    private void Post_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            LinesGrid.CommitEdit(DataGridEditingUnit.Cell, true);
            LinesGrid.CommitEdit(DataGridEditingUnit.Row, true);
            if (PartyBox.SelectedValue is not int partyId) throw new InvalidOperationException("Select a customer.");
            if (DispatchDatePicker.SelectedDate is not DateTime date) throw new InvalidOperationException("Select a dispatch date.");
            var requests = _lines.Where(x => x.DispatchNow > 0)
                .Select(x => new DispatchLineRequest(x.SalesOrderLineId, x.DispatchNow)).ToList();
            var number = _service.CreateConsolidatedDispatch(partyId, date, requests,
                TransporterBox.Text, VehicleBox.Text, LrBox.Text, NotesBox.Text);
            MessageBox.Show("Dispatch " + number + " posted successfully.", "UnitFlow360",
                MessageBoxButton.OK, MessageBoxImage.Information);
            DialogResult = true;
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Unable to post dispatch",
                MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }
}