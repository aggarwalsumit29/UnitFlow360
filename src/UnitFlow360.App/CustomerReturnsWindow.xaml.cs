using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using UnitFlow360.Infrastructure.Services;

namespace UnitFlow360.App;

public sealed record CustomerReturnPartyChoice(int Id, string Code, string Name)
{
    public string Display => $"{Code} - {Name}";
}

public sealed class CustomerReturnEntryLine
{
    public int DispatchLineId { get; init; }
    public string DispatchNumber { get; init; } = "";
    public string ItemCode { get; init; } = "";
    public string ItemName { get; init; } = "";
    public string Unit { get; init; } = "";
    public decimal Dispatched { get; init; }
    public decimal Returned { get; init; }
    public decimal Pending { get; init; }
    public decimal ReturnQuantity { get; set; }
    public string Disposition { get; set; } = "Restock";
}

public partial class CustomerReturnsWindow : Window
{
    private readonly PartyMaterialReturnService _service = new();
    private readonly ObservableCollection<CustomerReturnEntryLine> _lines = new();
    public IReadOnlyList<string> Dispositions { get; } =
        new[] { "Restock", "Quarantine", "Repair", "Reject", "Scrap" };

    public CustomerReturnsWindow()
    {
        InitializeComponent();
        ReturnLinesGrid.ItemsSource = _lines;
        ReturnDatePicker.SelectedDate = DateTime.Today;
        LoadParties();
        LoadRegister();
    }

    private void LoadParties()
    {
        var selectedId = PartyBox.SelectedValue is int id ? id : (int?)null;
        PartyBox.ItemsSource = new PartySupplierMasterService().GetParties()
            .Select(x => new CustomerReturnPartyChoice(x.Id, x.Code, x.Name)).ToList();
        if (selectedId.HasValue && PartyBox.Items.Cast<CustomerReturnPartyChoice>().Any(x => x.Id == selectedId.Value))
            PartyBox.SelectedValue = selectedId.Value;
        else if (PartyBox.Items.Count > 0 && PartyBox.SelectedIndex < 0)
            PartyBox.SelectedIndex = 0;
    }

    private void PartyBox_SelectionChanged(object sender, SelectionChangedEventArgs e) => LoadReturnableLines();

    private void LoadReturnableLines()
    {
        _lines.Clear();
        if (PartyBox?.SelectedValue is not int partyId) return;
        foreach (var row in _service.GetReturnableLines(partyId))
            _lines.Add(new CustomerReturnEntryLine
            {
                DispatchLineId = row.DispatchLineId, DispatchNumber = row.DispatchNumber,
                ItemCode = row.ItemCode, ItemName = row.ItemName, Unit = row.Unit,
                Dispatched = row.Dispatched, Returned = row.Returned, Pending = row.Pending
            });
    }

    private void PostReturn_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            CommitGrid(ReturnLinesGrid);
            if (PartyBox.SelectedValue is not int partyId)
                throw new InvalidOperationException("Select a customer.");
            var inputs = _lines.Where(x => x.ReturnQuantity > 0)
                .Select(x => new PartyReturnLineInput(x.DispatchLineId, x.ReturnQuantity, x.Disposition)).ToList();
            if (inputs.Count == 0)
                throw new InvalidOperationException("Enter a return quantity on at least one dispatch line.");
            var number = _service.ReceiveReturn(partyId, ReturnDatePicker.SelectedDate ?? DateTime.Today,
                inputs, ReferenceBox.Text, NotesBox.Text);
            MessageBox.Show($"Customer return {number} posted. Restock quantities were added to usable inventory; other dispositions remain outside usable stock.",
                "UnitFlow360", MessageBoxButton.OK, MessageBoxImage.Information);
            ReferenceBox.Clear();
            NotesBox.Clear();
            LoadReturnableLines();
            LoadRegister();
            DialogResult = true;
        }
        catch (Exception ex)
        {
            App.ShowRecoverableError(ex, "Unable to post customer return.");
        }
    }

    private void RegisterSearch_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (RegisterGrid is not null) LoadRegister();
    }

    private void LoadRegister()
        => RegisterGrid.ItemsSource = _service.GetReturns(RegisterSearchBox?.Text);

    private void Refresh_Click(object sender, RoutedEventArgs e)
    {
        LoadParties();
        LoadReturnableLines();
        LoadRegister();
    }

    private void ExportRegister_Click(object sender, RoutedEventArgs e)
    {
        var rows = _service.GetReturns(RegisterSearchBox.Text);
        var csv = CsvExportService.ToCsv(
            new[] { "Return No.", "Return Date", "Customer", "Reference", "Line Count", "Total Quantity" },
            rows.Select(x => new[]
            {
                x.ReturnNumber, x.ReturnDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                x.PartyName, x.Reference ?? "", x.LineCount.ToString(CultureInfo.InvariantCulture),
                x.TotalQuantity.ToString("0.###", CultureInfo.InvariantCulture)
            }));
        SaveCsv(csv, "UnitFlow360-Customer-Return-Register");
    }

    private void ExportDispositionSummary_Click(object sender, RoutedEventArgs e)
    {
        var rows = _service.GetDispositionSummary();
        var csv = CsvExportService.ToCsv(
            new[] { "Inspection Disposition", "Line Count", "Total Quantity" },
            rows.Select(x => new[]
            {
                x.Disposition, x.LineCount.ToString(CultureInfo.InvariantCulture),
                x.TotalQuantity.ToString("0.###", CultureInfo.InvariantCulture)
            }));
        SaveCsv(csv, "UnitFlow360-Customer-Return-Inspection-Summary");
    }

    private static void SaveCsv(string csv, string fileName)
    {
        var dialog = new SaveFileDialog
        {
            FileName = fileName + ".csv",
            Filter = "CSV files (*.csv)|*.csv",
            DefaultExt = ".csv",
            AddExtension = true
        };
        if (dialog.ShowDialog() == true)
            File.WriteAllText(dialog.FileName, csv, new System.Text.UTF8Encoding(true));
    }

    private static void CommitGrid(DataGrid grid)
    {
        grid.CommitEdit(DataGridEditingUnit.Cell, true);
        grid.CommitEdit(DataGridEditingUnit.Row, true);
    }
}
