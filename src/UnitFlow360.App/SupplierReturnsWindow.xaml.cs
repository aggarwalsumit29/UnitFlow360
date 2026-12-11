using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using Microsoft.EntityFrameworkCore;
using UnitFlow360.Infrastructure.Data;
using UnitFlow360.Infrastructure.Services;

namespace UnitFlow360.App;

public sealed record SupplierReturnSupplierChoice(int Id, string Code, string Name)
{
    public string Display => $"{Code} - {Name}";
}
public sealed record ReplacementPurchaseOrderChoice(string OrderNumber, string Display);

public sealed class SupplierReturnEntryLine
{
    public int GoodsReceiptLineId { get; init; }
    public string ReceiptNumber { get; init; } = "";
    public string PurchaseOrderNumber { get; init; } = "";
    public string ItemCode { get; init; } = "";
    public string ItemName { get; init; } = "";
    public string Unit { get; init; } = "";
    public decimal AcceptedQuantity { get; init; }
    public decimal PreviouslyReturned { get; init; }
    public decimal PendingReturn { get; init; }
    public decimal ReturnQuantity { get; set; }
    public string Reason { get; set; } = "";
}

public partial class SupplierReturnsWindow : Window
{
    private readonly SupplierReturnService _service = new();
    private readonly ObservableCollection<SupplierReturnEntryLine> _returnLines = new();

    public SupplierReturnsWindow()
    {
        InitializeComponent();
        ReturnLinesGrid.ItemsSource = _returnLines;
        ReturnDatePicker.SelectedDate = DateTime.Today;
        LoadSuppliers();
        LoadRegister();
    }

    private void LoadSuppliers()
    {
        using var db = DatabaseBootstrapper.CreateDbContext();
        SupplierBox.ItemsSource = db.Suppliers.AsNoTracking().Where(x => x.IsActive)
            .OrderBy(x => x.Name)
            .Select(x => new SupplierReturnSupplierChoice(x.Id, x.Code, x.Name)).ToList();
        if (SupplierBox.Items.Count > 0 && SupplierBox.SelectedIndex < 0)
            SupplierBox.SelectedIndex = 0;
    }

    private void SupplierBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        => LoadReturnableLines();

    private void LoadReturnableLines()
    {
        _returnLines.Clear();
        if (SupplierBox?.SelectedItem is not SupplierReturnSupplierChoice supplier) return;
        foreach (var line in _service.GetReturnableLines(supplier.Id))
        {
            _returnLines.Add(new SupplierReturnEntryLine
            {
                GoodsReceiptLineId = line.GoodsReceiptLineId,
                ReceiptNumber = line.ReceiptNumber,
                PurchaseOrderNumber = line.PurchaseOrderNumber,
                ItemCode = line.ItemCode,
                ItemName = line.ItemName,
                Unit = line.Unit,
                AcceptedQuantity = line.AcceptedQuantity,
                PreviouslyReturned = line.PreviouslyReturned,
                PendingReturn = line.PendingReturn
            });
        }
    }

    private void PostReturn_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            CommitGrid(ReturnLinesGrid);
            if (SupplierBox.SelectedItem is not SupplierReturnSupplierChoice supplier)
                throw new InvalidOperationException("Select a supplier.");
            var lines = _returnLines.Where(x => x.ReturnQuantity > 0)
                .Select(x => new SupplierReturnLineInput(x.GoodsReceiptLineId, x.ReturnQuantity, x.Reason))
                .ToList();
            if (lines.Count == 0)
                throw new InvalidOperationException("Enter a return quantity on at least one line.");
            var number = _service.CreateAndPostReturn(supplier.Id,
                ReturnDatePicker.SelectedDate ?? DateTime.Today, lines,
                SupplierReferenceBox.Text, NotesBox.Text);
            MessageBox.Show($"Supplier return {number} posted. Stock has been reduced for the returned quantities.",
                "UnitFlow360", MessageBoxButton.OK, MessageBoxImage.Information);
            SupplierReferenceBox.Clear();
            NotesBox.Clear();
            LoadReturnableLines();
            LoadRegister();
        }
        catch (Exception ex)
        {
            App.ShowRecoverableError(ex, "Unable to post supplier return.");
        }
    }

    private void RegisterSearch_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (RegisterGrid is not null) LoadRegister();
    }

    private void LoadRegister()
    {
        RegisterGrid.ItemsSource = _service.GetRegister(RegisterSearchBox?.Text);
        ReplacementPoBox.ItemsSource = null;
        SelectedReturnText.Text = "Select a return to link its replacement purchase order.";
    }

    private void RegisterGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (RegisterGrid.SelectedItem is not SupplierReturnRegisterRow selected)
        {
            ReplacementPoBox.ItemsSource = null;
            SelectedReturnText.Text = "No return selected";
            return;
        }

        SelectedReturnText.Text = $"{selected.ReturnNumber} — {selected.SupplierName} — {selected.ReplacementStatus}";
        using var db = DatabaseBootstrapper.CreateDbContext();
        ReplacementPoBox.ItemsSource = db.PurchaseOrders.AsNoTracking()
            .Where(x => x.SupplierId == selected.SupplierId
                && (x.Status == "Ordered" || x.Status == "PartiallyReceived" || x.Status == "Received"))
            .OrderByDescending(x => x.OrderDate).ThenByDescending(x => x.Id)
            .Select(x => new ReplacementPurchaseOrderChoice(x.OrderNumber,
                x.OrderNumber + " — " + x.Status + " — " + x.SupplierNameSnapshot)).ToList();
    }

    private void LinkReplacement_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            if (RegisterGrid.SelectedItem is not SupplierReturnRegisterRow selected)
                throw new InvalidOperationException("Select a supplier return in the register.");
            if (ReplacementPoBox.SelectedItem is not ReplacementPurchaseOrderChoice po)
                throw new InvalidOperationException("Select a replacement purchase order.");
            _service.LinkReplacementPurchaseOrder(selected.ReturnNumber, po.OrderNumber);
            MessageBox.Show($"Purchase order {po.OrderNumber} linked to supplier return {selected.ReturnNumber}.",
                "UnitFlow360", MessageBoxButton.OK, MessageBoxImage.Information);
            LoadRegister();
        }
        catch (Exception ex)
        {
            App.ShowRecoverableError(ex, "Unable to link replacement purchase order.");
        }
    }

    private void Refresh_Click(object sender, RoutedEventArgs e)
    {
        LoadSuppliers();
        LoadReturnableLines();
        LoadRegister();
    }

    private static void CommitGrid(DataGrid grid)
    {
        grid.CommitEdit(DataGridEditingUnit.Cell, true);
        grid.CommitEdit(DataGridEditingUnit.Row, true);
    }
}