using System.Globalization;
using UnitFlow360.Infrastructure.Services;
using System.Windows;
using System.Windows.Controls;

namespace UnitFlow360.App;

public partial class SupplierReturnsWindow : Window
{
    private readonly SupplierReturnService _service = new();

    public SupplierReturnsWindow()
    {
        InitializeComponent();
        LoadReturnables();
        LoadRegister();
    }

    private SupplierReturnableLine? SelectedReturnable => ReturnableGrid.SelectedItem as SupplierReturnableLine;
    private SupplierReturnRegisterRow? SelectedReturn => ReturnsGrid.SelectedItem as SupplierReturnRegisterRow;
    private SupplierReturnDetailLine? SelectedReturnLine => ReturnLinesGrid.SelectedItem as SupplierReturnDetailLine;

    private void LoadReturnables() => ReturnableGrid.ItemsSource = _service.GetReturnableLines(ReturnSearchBox.Text);
    private void LoadRegister() => ReturnsGrid.ItemsSource = _service.GetRegister(RegisterSearchBox.Text);

    private void LoadSelectedReturnLines()
    {
        var selected = SelectedReturn;
        ReturnLinesGrid.ItemsSource = selected is null
            ? Array.Empty<SupplierReturnDetailLine>()
            : _service.GetReturnLines(selected.ReturnNumber);
    }

    private void Refresh_Click(object sender, RoutedEventArgs e)
    {
        LoadReturnables();
        LoadRegister();
        LoadSelectedReturnLines();
    }

    private void ReturnSearch_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (ReturnableGrid is not null) LoadReturnables();
    }

    private void RegisterSearch_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (ReturnsGrid is not null) LoadRegister();
    }

    private void Returnable_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (SelectedReturnable is { } line)
        {
            SelectedLineText.Text = $"{line.ItemCode} — {line.ItemName} (GRN {line.ReceiptNumber})";
            ReturnQuantityBox.Text = line.PendingReturn.ToString("0.###", CultureInfo.InvariantCulture);
        }
        else
        {
            SelectedLineText.Text = "None";
            ReturnQuantityBox.Clear();
        }
    }

    private void IssueReturn_Click(object sender, RoutedEventArgs e)
    {
        var line = SelectedReturnable;
        if (line is null)
        {
            MessageBox.Show("Select a received item to return.", "UnitFlow360",
                MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }
        if (!decimal.TryParse(ReturnQuantityBox.Text, NumberStyles.Number, CultureInfo.InvariantCulture, out var quantity))
        {
            MessageBox.Show("Enter a valid return quantity using a dot for decimals.", "Invalid quantity",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        var type = (ReturnTypeBox.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "Replacement";
        if (MessageBox.Show($"Issue {type.ToLowerInvariant()} return of {quantity:0.###} {line.Unit} for {line.ItemCode}?",
            "Confirm Supplier Return", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
        try
        {
            var number = _service.IssueReturn(line.GoodsReceiptId, DateTime.Today, type,
                new[] { new SupplierReturnLineInput(line.GoodsReceiptLineId, quantity, ReturnReasonBox.Text) });
            MessageBox.Show($"Supplier return {number} has been issued. Stock has been reduced.",
                "Supplier Return Created", MessageBoxButton.OK, MessageBoxImage.Information);
            ReturnReasonBox.Clear();
            LoadReturnables();
            LoadRegister();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Unable to issue supplier return",
                MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void Returns_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (ReturnLinesGrid is not null) LoadSelectedReturnLines();
    }

    private void ReceiveReplacement_Click(object sender, RoutedEventArgs e)
    {
        var doc = SelectedReturn;
        var line = SelectedReturnLine;
        if (doc is null || line is null)
        {
            MessageBox.Show("Select a supplier return and one of its lines first.", "UnitFlow360",
                MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }
        if (!decimal.TryParse(ReplacementQuantityBox.Text, NumberStyles.Number, CultureInfo.InvariantCulture, out var quantity))
        {
            MessageBox.Show("Enter a valid replacement quantity using a dot for decimals.", "Invalid quantity",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        try
        {
            _service.ReceiveReplacement(doc.ReturnNumber, line.Id, quantity, DateTime.Today);
            ReplacementQuantityBox.Clear();
            LoadRegister();
            LoadSelectedReturnLines();
            LoadReturnables();
            MessageBox.Show("Replacement receipt recorded and usable stock increased.",
                "Replacement Received", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Unable to receive replacement",
                MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void SettleCredit_Click(object sender, RoutedEventArgs e)
    {
        var doc = SelectedReturn;
        if (doc is null)
        {
            MessageBox.Show("Select a supplier return first.", "UnitFlow360",
                MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }
        if (MessageBox.Show($"Mark credit for {doc.ReturnNumber} as settled?",
            "Confirm Credit Settlement", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
        try
        {
            _service.MarkCreditSettled(doc.ReturnNumber);
            LoadRegister();
            MessageBox.Show("Credit settlement status updated. No accounting or bank transaction was created.",
                "Credit Settled", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Unable to update credit status",
                MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }
}
