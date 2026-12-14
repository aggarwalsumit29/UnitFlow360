using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using UnitFlow360.Infrastructure.Services;

namespace UnitFlow360.App;

internal sealed record BomDraftLine(int ComponentItemId, string DisplayName, decimal QuantityPer, decimal ScrapPercent);

public partial class ProductionPlanningWindow : Window
{
    private readonly ProductionPlanningService _service = new();
    private readonly ObservableCollection<BomDraftLine> _draftLines = new();

    public ProductionPlanningWindow()
    {
        InitializeComponent();
        BomDraftGrid.ItemsSource = _draftLines;
        EffectiveFromPicker.SelectedDate = DateTime.Today;
        PlannedStartPicker.SelectedDate = DateTime.Today;
        LoadItems();
        RefreshBoms();
        RefreshOrders();
    }

    private void LoadItems()
    {
        var items = _service.GetActiveItems();
        FinishedItemBox.ItemsSource = items;
        ComponentItemBox.ItemsSource = items;
        if (items.Count > 0)
        {
            FinishedItemBox.SelectedIndex = 0;
            ComponentItemBox.SelectedIndex = 0;
        }
    }

    private void AddComponent_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            if (ComponentItemBox.SelectedItem is not ProductionItemOption item)
                throw new InvalidOperationException("Select a component item.");
            var quantity = decimal.Parse(QuantityPerBox.Text, CultureInfo.InvariantCulture);
            var scrap = decimal.Parse(ScrapPercentBox.Text, CultureInfo.InvariantCulture);
            if (_draftLines.Any(x => x.ComponentItemId == item.Id))
                throw new InvalidOperationException("This component is already in the draft BOM.");
            _draftLines.Add(new BomDraftLine(item.Id, item.DisplayName, quantity, scrap));
            UpdateDraftSummary();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Unable to add component", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void RemoveComponent_Click(object sender, RoutedEventArgs e)
    {
        if (BomDraftGrid.SelectedItem is BomDraftLine selected) _draftLines.Remove(selected);
        UpdateDraftSummary();
    }

    private void UpdateDraftSummary()
    {
        BomDraftSummary.Text = $"Components in new BOM: {_draftLines.Count}";
    }

    private void SaveBom_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            if (FinishedItemBox.SelectedItem is not ProductionItemOption finished)
                throw new InvalidOperationException("Select the finished item.");
            var id = _service.CreateBillOfMaterial(finished.Id, RevisionBox.Text,
                EffectiveFromPicker.SelectedDate ?? DateTime.Today,
                _draftLines.Select(x => new BomComponentInput(x.ComponentItemId, x.QuantityPer, x.ScrapPercent)));
            _draftLines.Clear();
            UpdateDraftSummary();
            RefreshBoms();
            MessageBox.Show($"BOM draft saved (ID {id}). Activate the revision after reviewing it.",
                "UnitFlow360", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Unable to save BOM", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void RefreshBoms_Click(object sender, RoutedEventArgs e) => RefreshBoms();

    private void RefreshBoms()
    {
        try
        {
            var rows = _service.GetBillOfMaterials();
            BomGrid.ItemsSource = rows;
            var active = rows.Where(x => x.Status == "Active").ToList();
            CalculatorBomBox.ItemsSource = active;
            OrderBomBox.ItemsSource = active;
            if (active.Count > 0)
            {
                CalculatorBomBox.SelectedIndex = 0;
                OrderBomBox.SelectedIndex = 0;
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Unable to load BOMs", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void ActivateBom_Click(object sender, RoutedEventArgs e)
    {
        if (BomGrid.SelectedItem is not BillOfMaterialListRow selected)
        {
            MessageBox.Show("Select a BOM revision to activate.", "UnitFlow360",
                MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }
        try
        {
            _service.ActivateBillOfMaterial(selected.Id);
            RefreshBoms();
            MessageBox.Show("BOM revision activated.", "UnitFlow360",
                MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Unable to activate BOM", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void Calculate_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            if (CalculatorBomBox.SelectedItem is not BillOfMaterialListRow bom)
                throw new InvalidOperationException("Select an active BOM revision.");
            var quantity = decimal.Parse(PlanQuantityBox.Text, CultureInfo.InvariantCulture);
            var rows = _service.CalculateMaterialRequirements(bom.Id, quantity);
            MaterialGrid.ItemsSource = rows;
            MaterialSummaryText.Text = $"Components: {rows.Count}    Required quantity: {rows.Sum(x => x.RequiredQuantity):N3}    " +
                $"Shortage quantity: {rows.Sum(x => x.Shortage):N3}    Items with shortage: {rows.Count(x => x.Shortage > 0)}";
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Unable to calculate material requirements",
                MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void CreateOrder_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            if (OrderBomBox.SelectedItem is not BillOfMaterialListRow bom)
                throw new InvalidOperationException("Select an active BOM revision.");
            var quantity = decimal.Parse(OrderQuantityBox.Text, CultureInfo.InvariantCulture);
            var number = _service.CreateProductionOrder(bom.Id, quantity,
                PlannedStartPicker.SelectedDate ?? DateTime.Today, RequiredByPicker.SelectedDate);
            RefreshOrders();
            MessageBox.Show($"Planned production order {number} created. Material shortages do not block planning.",
                "UnitFlow360", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Unable to create production order",
                MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void RefreshOrders_Click(object sender, RoutedEventArgs e) => RefreshOrders();

    private void RefreshOrders()
    {
        try { ProductionOrderGrid.ItemsSource = _service.GetProductionOrders(); }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Unable to load production orders",
                MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void CancelOrder_Click(object sender, RoutedEventArgs e)
    {
        if (ProductionOrderGrid.SelectedItem is not ProductionOrderListRow selected)
        {
            MessageBox.Show("Select a planned production order to cancel.", "UnitFlow360",
                MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }
        if (MessageBox.Show($"Cancel production order {selected.OrderNumber}?", "Confirm cancellation",
            MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
        try
        {
            _service.CancelProductionOrder(selected.OrderNumber);
            RefreshOrders();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Unable to cancel production order",
                MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void Close_Click(object sender, RoutedEventArgs e) => Close();
}