using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows;
using UnitFlow360.Infrastructure.Services;

namespace UnitFlow360.App;

internal sealed record ProductionExecutionOrderOption(string OrderNumber, string FinishedItemName,
    decimal PlannedQuantity, decimal ProducedQuantity, decimal RemainingQuantity, string Status)
{
    public string DisplayName => $"{OrderNumber} - {FinishedItemName} ({Status})";
}
internal sealed record IssueDraftRow(int ItemId, string ItemCode, decimal Quantity);
internal sealed record ReturnDraftRow(int ItemId, string ItemCode, decimal Quantity);

public partial class ProductionExecutionWindow : Window
{
    private readonly ProductionExecutionService _service = new();
    private readonly ObservableCollection<IssueDraftRow> _issueDraft = new();
    private readonly ObservableCollection<ReturnDraftRow> _returnDraft = new();

    public ProductionExecutionWindow()
    {
        InitializeComponent();
        IssueDraftGrid.ItemsSource = _issueDraft;
        ReturnDraftGrid.ItemsSource = _returnDraft;
        IssueDatePicker.SelectedDate = DateTime.Today;
        ReceiptDatePicker.SelectedDate = DateTime.Today;
        ReturnDatePicker.SelectedDate = DateTime.Today;
        RefreshOrders();
        RefreshRegister();
    }

    private void Refresh_Click(object sender, RoutedEventArgs e) => RefreshOrders();
    private void RefreshOrders()
    {
        try
        {
            var previous = (OrderBox.SelectedItem as ProductionExecutionOrderOption)?.OrderNumber;
            var rows = _service.GetOrders();
            var options = rows.Select(x => new ProductionExecutionOrderOption(x.OrderNumber,
                x.FinishedItemName, x.PlannedQuantity, x.ProducedQuantity, x.RemainingQuantity, x.Status)).ToList();
            OrderBox.ItemsSource = options;
            var selected = options.FirstOrDefault(x => x.OrderNumber == previous);
            if (selected is not null) OrderBox.SelectedItem = selected;
            else if (options.Count > 0) OrderBox.SelectedIndex = 0;
            else ClearOrder();
            LoadSelectedOrder();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Unable to load production orders", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void Order_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
        => LoadSelectedOrder();

    private void LoadSelectedOrder()
    {
        if (OrderBox.SelectedItem is not ProductionExecutionOrderOption selected)
        {
            ClearOrder();
            return;
        }
        try
        {
            var rows = _service.GetIssueComponents(selected.OrderNumber);
            ComponentGrid.ItemsSource = rows;
            ReturnComponentGrid.ItemsSource = rows.Where(x => x.Issued > 0).ToList();
            ReturnItemBox.ItemsSource = rows.Where(x => x.Issued > 0)
                .Select(x => new ProductionItemOption(x.ItemId, x.ItemCode, x.ItemName, x.Unit)).ToList();
            if (ReturnItemBox.Items.Count > 0) ReturnItemBox.SelectedIndex = 0;
            ReturnOrderText.Text = $"{selected.OrderNumber} — {selected.FinishedItemName} ({selected.Status})";
            IssueItemBox.ItemsSource = rows.Where(x => x.RemainingToIssue > 0)
                .Select(x => new ProductionItemOption(x.ItemId, x.ItemCode, x.ItemName, x.Unit)).ToList();
            if (IssueItemBox.Items.Count > 0) IssueItemBox.SelectedIndex = 0;
            OrderSummaryText.Text = $"{selected.OrderNumber}    Status: {selected.Status}    Planned: {selected.PlannedQuantity:N3}    " +
                $"Produced: {selected.ProducedQuantity:N3}    Remaining: {selected.RemainingQuantity:N3}";
        }
        catch (Exception ex)
        {
            ComponentGrid.ItemsSource = null;
            IssueItemBox.ItemsSource = null;
            OrderSummaryText.Text = ex.Message;
        }
    }

    private void ClearOrder()
    {
        ComponentGrid.ItemsSource = null;
        ReturnComponentGrid.ItemsSource = null;
        ReturnItemBox.ItemsSource = null;
        ReturnOrderText.Text = "No production order selected.";
        IssueItemBox.ItemsSource = null;
        OrderSummaryText.Text = "No production order selected.";
        _issueDraft.Clear();
        _returnDraft.Clear();
    }

    private void Release_Click(object sender, RoutedEventArgs e)
    {
        if (OrderBox.SelectedItem is not ProductionExecutionOrderOption selected) return;
        try
        {
            _service.ReleaseOrder(selected.OrderNumber);
            RefreshOrders();
            MessageBox.Show("Production order released. You can now post material issues.",
                "UnitFlow360", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Unable to release order", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void AddIssueLine_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            if (IssueItemBox.SelectedItem is not ProductionItemOption item)
                throw new InvalidOperationException("Select a component with quantity remaining to issue.");
            var quantity = decimal.Parse(IssueQuantityBox.Text, CultureInfo.InvariantCulture);
            if (quantity <= 0 || decimal.Round(quantity, 3) != quantity)
                throw new InvalidOperationException("Enter a positive quantity with up to 3 decimal places.");
            if (_issueDraft.Any(x => x.ItemId == item.Id))
                throw new InvalidOperationException("This component is already in the draft issue. Remove it first to change its quantity.");
            _issueDraft.Add(new IssueDraftRow(item.Id, item.Code, quantity));
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Unable to add issue line", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void RemoveIssueLine_Click(object sender, RoutedEventArgs e)
    {
        if (IssueDraftGrid.SelectedItem is IssueDraftRow selected) _issueDraft.Remove(selected);
    }

    private void PostIssue_Click(object sender, RoutedEventArgs e)
    {
        if (OrderBox.SelectedItem is not ProductionExecutionOrderOption order) return;
        try
        {
            var number = _service.IssueMaterials(order.OrderNumber,
                _issueDraft.Select(x => new ProductionIssueInput(x.ItemId, x.Quantity)),
                IssueDatePicker.SelectedDate ?? DateTime.Today);
            _issueDraft.Clear();
            RefreshOrders();
            RefreshRegister();
            MessageBox.Show($"Material issue {number} posted. Stock has been reduced.",
                "UnitFlow360", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Unable to post material issue", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void Receive_Click(object sender, RoutedEventArgs e)
    {
        if (OrderBox.SelectedItem is not ProductionExecutionOrderOption order) return;
        try
        {
            var quantity = decimal.Parse(FinishedQuantityBox.Text, CultureInfo.InvariantCulture);
            var number = _service.ReceiveFinishedGoods(order.OrderNumber, quantity,
                ReceiptDatePicker.SelectedDate ?? DateTime.Today);
            RefreshOrders();
            RefreshRegister();
            MessageBox.Show($"Finished goods receipt {number} posted. Finished item stock has increased.",
                "UnitFlow360", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Unable to receive finished goods", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void AddReturnLine_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            if (ReturnItemBox.SelectedItem is not ProductionItemOption item)
                throw new InvalidOperationException("Select a component with a net issued quantity.");
            var quantity = decimal.Parse(ReturnQuantityBox.Text, CultureInfo.InvariantCulture);
            if (quantity <= 0 || decimal.Round(quantity, 3) != quantity)
                throw new InvalidOperationException("Enter a positive return quantity with up to 3 decimal places.");
            if (_returnDraft.Any(x => x.ItemId == item.Id))
                throw new InvalidOperationException("This component is already in the return draft. Remove it first to change its quantity.");
            _returnDraft.Add(new ReturnDraftRow(item.Id, item.Code, quantity));
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Unable to add return line", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void RemoveReturnLine_Click(object sender, RoutedEventArgs e)
    {
        if (ReturnDraftGrid.SelectedItem is ReturnDraftRow selected) _returnDraft.Remove(selected);
    }

    private void PostReturn_Click(object sender, RoutedEventArgs e)
    {
        if (OrderBox.SelectedItem is not ProductionExecutionOrderOption order) return;
        try
        {
            var number = _service.ReturnUnusedMaterials(order.OrderNumber,
                _returnDraft.Select(x => new ProductionMaterialReturnInput(x.ItemId, x.Quantity)),
                ReturnDatePicker.SelectedDate ?? DateTime.Today);
            _returnDraft.Clear();
            RefreshOrders();
            RefreshRegister();
            MessageBox.Show($"Material return {number} posted. Returned components have been added back to usable stock.",
                "UnitFlow360", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Unable to post material return", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void CloseOrder_Click(object sender, RoutedEventArgs e)
    {
        if (OrderBox.SelectedItem is not ProductionExecutionOrderOption order) return;
        if (MessageBox.Show($"Close production order {order.OrderNumber}? The order must have its full planned output received.",
            "Confirm production close-out", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
        try
        {
            _service.CloseOrder(order.OrderNumber, DateTime.Today);
            RefreshOrders();
            RefreshRegister();
            MessageBox.Show("Production order closed after quantity and material reconciliation.",
                "UnitFlow360", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Unable to close production order", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void RefreshRegister_Click(object sender, RoutedEventArgs e) => RefreshRegister();
    private void RefreshRegister()
    {
        try { ExecutionRegisterGrid.ItemsSource = _service.GetExecutionRegister(); }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Unable to load execution register",
                MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void Close_Click(object sender, RoutedEventArgs e) => Close();
}