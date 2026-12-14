using System.Windows;
using Microsoft.Win32;
using System.IO;
using System.Globalization;
using System.Windows.Controls;
using UnitFlow360.Core.Entities;
using UnitFlow360.Infrastructure.Services;

namespace UnitFlow360.App;

internal sealed record DashboardTopCustomerRow(string Customer, int Orders, decimal NetOrderValue, decimal OutstandingQuantity);
internal sealed record DashboardTopSupplierRow(string Supplier, int PurchaseOrders, decimal RecordedPurchaseValue, decimal PendingQuantity);
internal sealed record DashboardMonthlyTrendRow(string Month, int Orders, decimal CustomerOrderValue, int PurchaseOrders, decimal PurchaseOrderValue, int Dispatches, decimal DispatchedQuantity);

public partial class MainWindow : Window
{
    private readonly ItemMasterService _service = new();
    private readonly PartySupplierMasterService _partyService = new();
    private readonly InventoryService _inventoryService = new();
    private int? _selectedCategoryId;
    private readonly SalesOrderService _salesOrderService = new();
    private readonly DispatchService _dispatchService = new();
    private readonly DashboardService _dashboardService = new();

    public MainWindow()
    {
        InitializeComponent();
        LoadItems();
        LoadCategories();
        LoadParties();
        LoadSuppliers();
        LoadInventory();
        LoadItemLedger();
        LoadSalesOrders();
        LoadPartyOrderHistory();
        LoadPendingAgeing();
        LoadDashboard();
        LoadDispatches();
    }

    private void OpenPacking_Click(object sender, RoutedEventArgs e)
    {
        if (new PackingWindow { Owner = this }.ShowDialog() == true)
        {
            LoadSalesOrders();
            LoadDispatches();
            LoadInventory();
            LoadDashboard();
        }
    }

    private void OpenProcurement_Click(object sender, RoutedEventArgs e)
    {
        if (new ProcurementWindow { Owner = this }.ShowDialog() == true)
        {
            LoadInventory();
            LoadDashboard();
        }
    }

    private void OpenBackupRestore_Click(object sender, RoutedEventArgs e)
    {
        new BackupRestoreWindow { Owner = this }.ShowDialog();
    }

    private void OpenReports_Click(object sender, RoutedEventArgs e)
    {
        new ReportsCentreWindow { Owner = this }.ShowDialog();
    }

    private void OpenReplenishment_Click(object sender, RoutedEventArgs e)
    {
        new ReplenishmentPlanningWindow { Owner = this }.ShowDialog();
    }

    private void OpenProductionPlanning_Click(object sender, RoutedEventArgs e)
    {
        new ProductionPlanningWindow { Owner = this }.ShowDialog();
        LoadInventory();
        LoadDashboard();
    }

    private void OpenProductionExecution_Click(object sender, RoutedEventArgs e)
    {
        new ProductionExecutionWindow { Owner = this }.ShowDialog();
        LoadInventory();
        LoadItemLedger();
        LoadDashboard();
    }

    private void LoadInventory()
    {
        if (InventoryGrid is null) return;
        InventoryGrid.ItemsSource = _inventoryService.GetBalances(InventorySearchBox?.Text);
        StockLedgerGrid.ItemsSource = _inventoryService.GetLedgerRows();
        LoadStockRegister();
    }

    private void OpenCustomerReturns_Click(object sender, RoutedEventArgs e)
    {
        if (new CustomerReturnsWindow { Owner = this }.ShowDialog() == true)
        {
            LoadInventory();
            LoadItemLedger();
            LoadDashboard();
        }
    }

    private void LoadStockRegister()
    {
        if (StockRegisterGrid is null) return;
        var type = (StockRegisterTypeFilter?.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "All";
        try
        {
            StockRegisterGrid.ItemsSource = _inventoryService.GetMovementRegister(
                StockRegisterSearchBox?.Text, type, StockRegisterFromDate?.SelectedDate,
                StockRegisterToDate?.SelectedDate);
        }
        catch (InvalidOperationException ex)
        {
            StockRegisterGrid.ItemsSource = Array.Empty<StockMovementRegisterRow>();
            MessageBox.Show(ex.Message, "Invalid stock register filters",
                MessageBoxButton.OK, MessageBoxImage.Information);
        }
    }

    private void StockRegisterSearch_TextChanged(object sender, TextChangedEventArgs e) => LoadStockRegister();

    private void StockRegisterType_SelectionChanged(object sender, SelectionChangedEventArgs e) => LoadStockRegister();

    private void RefreshStockRegister_Click(object sender, RoutedEventArgs e) => LoadStockRegister();

    private void ClearStockRegisterDates_Click(object sender, RoutedEventArgs e)
    {
        StockRegisterFromDate.SelectedDate = null;
        StockRegisterToDate.SelectedDate = null;
        LoadStockRegister();
    }

    private void ExportStockRegister_Click(object sender, RoutedEventArgs e)
    {
        var type = (StockRegisterTypeFilter.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "All";
        IReadOnlyList<StockMovementRegisterRow> rows;
        try
        {
            rows = _inventoryService.GetMovementRegister(StockRegisterSearchBox?.Text, type,
                StockRegisterFromDate?.SelectedDate, StockRegisterToDate?.SelectedDate);
        }
        catch (InvalidOperationException ex)
        {
            MessageBox.Show(ex.Message, "Invalid stock register filters",
                MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        var csv = CsvExportService.ToCsv(
            new[] { "Date", "Document No.", "Movement Type", "Item Code", "Item Name", "Unit", "Quantity", "Reference", "Notes" },
            rows.Select(x => new[]
            {
                x.MovementDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                x.DocumentNumber, x.MovementType, x.ItemCode, x.ItemName, x.UnitOfMeasure,
                x.Quantity.ToString("0.###", CultureInfo.InvariantCulture), x.Reference, x.Notes
            }));
        SaveCsv(csv, "UnitFlow360-Stock-Movement-Register");
    }

    private void ManageQuarantine_Click(object sender, RoutedEventArgs e)
    {
        if (new QuarantineReleaseWindow { Owner = this }.ShowDialog() == true)
        {
            LoadInventory();
            LoadItemLedger();
        }
    }

    private void LoadItemLedger()
    {
        if (LedgerItemBox is null) return;
        var selectedId = LedgerItemBox.SelectedValue is int id ? id : (int?)null;
        LedgerItemBox.ItemsSource = _inventoryService.GetActiveItems();
        if (selectedId.HasValue && _inventoryService.GetActiveItems().Any(x => x.Id == selectedId.Value))
            LedgerItemBox.SelectedValue = selectedId.Value;
        else if (LedgerItemBox.Items.Count > 0)
            LedgerItemBox.SelectedIndex = 0;
        else
            ItemLedgerGrid.ItemsSource = Array.Empty<ItemStockLedgerRow>();
        LoadSelectedItemLedger();
    }

    private void LoadSelectedItemLedger()
    {
        if (LedgerItemBox?.SelectedValue is int itemId)
            ItemLedgerGrid.ItemsSource = _inventoryService.GetItemLedger(itemId);
        else if (ItemLedgerGrid is not null)
            ItemLedgerGrid.ItemsSource = Array.Empty<ItemStockLedgerRow>();
    }

    private void LedgerItem_SelectionChanged(object sender, SelectionChangedEventArgs e) => LoadSelectedItemLedger();
    private void RefreshItemLedger_Click(object sender, RoutedEventArgs e) => LoadItemLedger();

    private void InventorySearch_TextChanged(object sender, TextChangedEventArgs e) => LoadInventory();
    private void RefreshInventory_Click(object sender, RoutedEventArgs e) => LoadInventory();

    private void NewStockMovement_Click(object sender, RoutedEventArgs e)
    {
        var editor = new StockMovementEditorWindow { Owner = this };
        if (editor.ShowDialog() == true) { LoadInventory(); LoadItemLedger(); }
    }

    private void OpenStocktake_Click(object sender, RoutedEventArgs e)
    {
        var window = new StocktakeWindow { Owner = this };
        if (window.ShowDialog() == true)
        {
            LoadInventory();
            LoadItemLedger();
            LoadDashboard();
        }
    }

    private void ExportInventory_Click(object sender, RoutedEventArgs e)
    {
        var rows = _inventoryService.GetBalances(InventorySearchBox?.Text);
        var csv = CsvExportService.ToCsv(
            new[] { "Item Code", "Item Name", "Category", "Unit", "On Hand", "Reserved", "Available", "Reorder Level", "Target Stock", "Status" },
            rows.Select(x => new[]
            {
                x.ItemCode, x.ItemName, x.CategoryName, x.UnitOfMeasure,
                x.OnHand.ToString("0.###", CultureInfo.InvariantCulture),
                x.Reserved.ToString("0.###", CultureInfo.InvariantCulture),
                x.Available.ToString("0.###", CultureInfo.InvariantCulture),
                x.ReorderLevel.ToString("0.###", CultureInfo.InvariantCulture),
                x.TargetStockLevel.ToString("0.###", CultureInfo.InvariantCulture), x.Status
            }));
        SaveCsv(csv, "UnitFlow360-Inventory");
    }

    private void ExportItemLedger_Click(object sender, RoutedEventArgs e)
    {
        if (LedgerItemBox?.SelectedValue is not int itemId)
        {
            MessageBox.Show("Select an item before exporting its ledger.", "UnitFlow360",
                MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        var rows = _inventoryService.GetItemLedger(itemId);
        var csv = CsvExportService.ToCsv(
            new[] { "Date", "Document No.", "Movement Type", "Reference", "Stock In", "Stock Out", "Running Balance", "Notes" },
            rows.Select(x => new[]
            {
                x.MovementDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                x.DocumentNumber, x.MovementType, x.Reference,
                x.StockIn.ToString("0.###", CultureInfo.InvariantCulture),
                x.StockOut.ToString("0.###", CultureInfo.InvariantCulture),
                x.Balance.ToString("0.###", CultureInfo.InvariantCulture), x.Notes
            }));
        SaveCsv(csv, "UnitFlow360-Item-Ledger");
    }

    private void SaveCsv(string csv, string defaultName)
    {
        var dialog = new SaveFileDialog
        {
            Title = "Export report to CSV",
            Filter = "CSV files (*.csv)|*.csv",
            DefaultExt = ".csv",
            AddExtension = true,
            FileName = defaultName + "-" + DateTime.Now.ToString("yyyyMMdd-HHmm", CultureInfo.InvariantCulture) + ".csv"
        };
        if (dialog.ShowDialog(this) != true) return;
        try
        {
            File.WriteAllText(dialog.FileName, csv, new System.Text.UTF8Encoding(true));
            MessageBox.Show("CSV report exported successfully.", "UnitFlow360",
                MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show("The report could not be saved. " + ex.Message, "Export failed",
                MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }


    private void LoadSalesOrders()
    {
        if (SalesOrdersGrid is null) return;
        var status = (SalesOrderStatusFilter.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "All";
        SalesOrdersGrid.ItemsSource = _salesOrderService.GetOrderSummaries(SalesOrderSearchBox?.Text, status, SalesOrderFromDate?.SelectedDate, SalesOrderToDate?.SelectedDate);
    }
    private void SalesOrderSearch_TextChanged(object sender, TextChangedEventArgs e) => LoadSalesOrders();
    private void SalesOrderStatus_SelectionChanged(object sender, SelectionChangedEventArgs e) => LoadSalesOrders();
    private void SalesOrderDate_Changed(object sender, SelectionChangedEventArgs e) => LoadSalesOrders();
    private void RefreshSalesOrders_Click(object sender, RoutedEventArgs e) => LoadSalesOrders();
    private void ClearSalesOrderDates_Click(object sender, RoutedEventArgs e)
    {
        SalesOrderFromDate.SelectedDate = null;
        SalesOrderToDate.SelectedDate = null;
        LoadSalesOrders();
    }
    private void ExportSalesOrders_Click(object sender, RoutedEventArgs e)
    {
        var status = (SalesOrderStatusFilter.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "All";
        var rows = _salesOrderService.GetOrderSummaries(SalesOrderSearchBox?.Text, status, SalesOrderFromDate?.SelectedDate, SalesOrderToDate?.SelectedDate);
        var csv = CsvExportService.ToCsv(
            new[] { "Order No.", "Order Date", "Required By", "Party Code", "Party Name", "Status", "Lines", "Total Qty", "Gross", "Discount", "Net Amount", "Overdue", "Days To Due" },
            rows.Select(x => new[] { x.OrderNumber, x.OrderDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                x.RequiredByDate?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) ?? "", x.PartyCode, x.PartyName, x.Status,
                x.LineCount.ToString(CultureInfo.InvariantCulture), x.TotalQuantity.ToString("0.###", CultureInfo.InvariantCulture),
                x.GrossAmount.ToString("0.00", CultureInfo.InvariantCulture), x.DiscountAmount.ToString("0.00", CultureInfo.InvariantCulture),
                x.NetAmount.ToString("0.00", CultureInfo.InvariantCulture), x.IsOverdue ? "Yes" : "No", x.DaysToDue.ToString(CultureInfo.InvariantCulture) }));
        SaveCsv(csv, "UnitFlow360-Sales-Orders");
    }


    private string? SelectedSalesOrderNumber => (SalesOrdersGrid?.SelectedItem as SalesOrderSummaryRow)?.OrderNumber;

    private void SalesOrdersGrid_SelectionChanged(object sender, SelectionChangedEventArgs e) { }

    private void OpenPendingItemDemand_Click(object sender, RoutedEventArgs e)
    {
        new PendingItemDemandWindow { Owner = this }.ShowDialog();
    }

    private void NewSalesOrder_Click(object sender, RoutedEventArgs e)
    {
        if (new SalesOrderEditorWindow { Owner = this }.ShowDialog() == true) LoadSalesOrders();
    }

    private void EditSalesOrder_Click(object sender, RoutedEventArgs e)
    {
        if (SelectedSalesOrderNumber is not string number) { MessageBox.Show("Select an order first.", "UnitFlow360", MessageBoxButton.OK, MessageBoxImage.Information); return; }
        var order = _salesOrderService.GetOrder(number);
        if (order is null) { MessageBox.Show("Order not found.", "UnitFlow360", MessageBoxButton.OK, MessageBoxImage.Warning); return; }
        var amendConfirmed = order.Status == "Confirmed";
        if (order.Status != "Draft" && (!amendConfirmed || !_salesOrderService.CanAmendConfirmedOrder(number)))
        {
            MessageBox.Show("Draft orders can be edited. A confirmed order can be amended only before any dispatch has been recorded. Partially dispatched and dispatched orders cannot be amended.", "UnitFlow360", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }
        if (new SalesOrderEditorWindow(order, amendConfirmed) { Owner = this }.ShowDialog() == true)
        {
            LoadSalesOrders();
            LoadInventory();
            LoadDashboard();
        }
    }

    private void ConfirmSalesOrder_Click(object sender, RoutedEventArgs e)
    {
        if (SelectedSalesOrderNumber is not string number) { MessageBox.Show("Select a draft order first.", "UnitFlow360", MessageBoxButton.OK, MessageBoxImage.Information); return; }
        if (MessageBox.Show("Confirm this order? Its quantities will be reserved from available inventory.", "Confirm order", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
        try { _salesOrderService.Confirm(number); LoadSalesOrders(); LoadInventory(); }
        catch (Exception ex) { MessageBox.Show(ex.Message, "Unable to confirm order", MessageBoxButton.OK, MessageBoxImage.Warning); }
    }

    private void CancelSalesOrder_Click(object sender, RoutedEventArgs e)
    {
        if (SelectedSalesOrderNumber is not string number) { MessageBox.Show("Select an order first.", "UnitFlow360", MessageBoxButton.OK, MessageBoxImage.Information); return; }
        var reasonDialog = new CancellationReasonWindow(number) { Owner = this };
        if (reasonDialog.ShowDialog() != true) return;
        try
        {
            _salesOrderService.Cancel(number, reasonDialog.CancellationReason);
            LoadSalesOrders();
            LoadInventory();
            LoadDashboard();
            LoadPendingAgeing();
        }
        catch (Exception ex)
        {
            App.ShowRecoverableError(ex, "Unable to cancel the sales order. No changes were committed.");
        }
    }


    private void LoadPartyOrderHistory()
    {
        if (PartyOrderHistoryBox is null || PartyOrderHistoryGrid is null) return;
        var selectedId = PartyOrderHistoryBox.SelectedValue is int id ? id : (int?)null;
        PartyOrderHistoryBox.ItemsSource = _salesOrderService.GetActiveParties();
        if (selectedId.HasValue && PartyOrderHistoryBox.Items.Cast<SalesOrderPartyOption>().Any(x => x.Id == selectedId.Value))
            PartyOrderHistoryBox.SelectedValue = selectedId.Value;
        else if (PartyOrderHistoryBox.Items.Count > 0)
            PartyOrderHistoryBox.SelectedIndex = 0;
        else
            PartyOrderHistoryGrid.ItemsSource = Array.Empty<PartyOrderHistoryRow>();
        LoadSelectedPartyOrderHistory();
    }

    private void LoadSelectedPartyOrderHistory()
    {
        if (PartyOrderHistoryBox?.SelectedValue is int partyId && PartyOrderHistoryGrid is not null)
            PartyOrderHistoryGrid.ItemsSource = _salesOrderService.GetPartyOrderHistory(partyId);
    }

    private void PartyOrderHistory_SelectionChanged(object sender, SelectionChangedEventArgs e) => LoadSelectedPartyOrderHistory();
    private void RefreshPartyOrderHistory_Click(object sender, RoutedEventArgs e) => LoadPartyOrderHistory();

    private void ExportPartyOrderHistory_Click(object sender, RoutedEventArgs e)
    {
        if (PartyOrderHistoryBox?.SelectedItem is not SalesOrderPartyOption party)
        {
            MessageBox.Show("Select a customer before exporting order history.", "UnitFlow360",
                MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }
        var rows = _salesOrderService.GetPartyOrderHistory(party.Id);
        var csv = CsvExportService.ToCsv(
            new[] { "Order No.", "Order Date", "Required By", "Status", "Lines", "Ordered Qty", "Dispatched Qty", "Pending Qty", "Net Amount" },
            rows.Select(x => new[] { x.OrderNumber, x.OrderDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                x.RequiredByDate?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) ?? "", x.Status,
                x.LineCount.ToString(CultureInfo.InvariantCulture), x.OrderedQuantity.ToString("0.###", CultureInfo.InvariantCulture),
                x.DispatchedQuantity.ToString("0.###", CultureInfo.InvariantCulture), x.PendingQuantity.ToString("0.###", CultureInfo.InvariantCulture),
                x.NetAmount.ToString("0.00", CultureInfo.InvariantCulture) }));
        SaveCsv(csv, "UnitFlow360-" + party.Code + "-Order-History");
    }
    private void LoadPendingAgeing()
    {
        if (PendingAgeingGrid is null) return;
        var rows = _salesOrderService.GetPendingOrdersAtLeastDaysOld(15);
        PendingAgeingGrid.ItemsSource = rows;
        if (PendingAgeingSummaryText is not null)
            PendingAgeingSummaryText.Text = $"Orders awaiting completion: {rows.Count}    Customers: {rows.Select(x => x.PartyCode).Distinct().Count()}    Pending quantity: {rows.Sum(x => x.PendingQuantity):0.###}";
    }

    private void RefreshPendingAgeing_Click(object sender, RoutedEventArgs e) => LoadPendingAgeing();

    private void ExportPendingAgeing_Click(object sender, RoutedEventArgs e)
    {
        var rows = _salesOrderService.GetPendingOrdersAtLeastDaysOld(15);
        var csv = CsvExportService.ToCsv(
            new[] { "Order No.", "Order Date", "Age Days", "Party Code", "Party Name", "Status", "Lines", "Ordered Qty", "Dispatched Qty", "Pending Qty" },
            rows.Select(x => new[] { x.OrderNumber, x.OrderDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                x.AgeDays.ToString(CultureInfo.InvariantCulture), x.PartyCode, x.PartyName, x.Status,
                x.LineCount.ToString(CultureInfo.InvariantCulture), x.OrderedQuantity.ToString("0.###", CultureInfo.InvariantCulture),
                x.DispatchedQuantity.ToString("0.###", CultureInfo.InvariantCulture), x.PendingQuantity.ToString("0.###", CultureInfo.InvariantCulture) }));
        SaveCsv(csv, "UnitFlow360-Pending-Order-Ageing");
    }
    private void LoadDashboard()
    {
        if (DashboardPendingOrdersGrid is null) return;
        var overview = _dashboardService.GetOverview();
        var m = overview.Metrics;
        DashActiveItems.Text = m.ActiveItems.ToString("N0", CultureInfo.InvariantCulture);
        DashOutOfStock.Text = m.OutOfStockItems.ToString("N0", CultureInfo.InvariantCulture);
        DashReorder.Text = m.ReorderItems.ToString("N0", CultureInfo.InvariantCulture);
        DashCustomers.Text = m.ActiveCustomers.ToString("N0", CultureInfo.InvariantCulture);
        DashSuppliers.Text = m.ActiveSuppliers.ToString("N0", CultureInfo.InvariantCulture);
        DashDraftOrders.Text = m.DraftOrders.ToString("N0", CultureInfo.InvariantCulture);
        DashOpenOrders.Text = m.OpenOrders.ToString("N0", CultureInfo.InvariantCulture);
        DashPartialOrders.Text = m.PartiallyDispatchedOrders.ToString("N0", CultureInfo.InvariantCulture);
        DashOverdueOrders.Text = m.OverdueOrders.ToString("N0", CultureInfo.InvariantCulture);
        DashAgeingOrders.Text = m.OrdersOlderThan15Days.ToString("N0", CultureInfo.InvariantCulture);
        DashMonthlyDispatches.Text = m.DispatchesThisMonth.ToString("N0", CultureInfo.InvariantCulture);
        DashMonthlyDispatchLines.Text = m.DispatchLinesThisMonth.ToString("N0", CultureInfo.InvariantCulture);
        DashboardPendingOrdersGrid.ItemsSource = overview.PendingOrders;
        DashboardPartyAgeingGrid.ItemsSource = overview.PartyAgeing;

        try
        {
            var sales = _salesOrderService.GetOrderSummaries();
            var pending = _salesOrderService.GetPendingOrdersAtLeastDaysOld(0);
            var customers = sales.GroupBy(x => new { x.PartyCode, x.PartyName })
                .Select(g => new DashboardTopCustomerRow(g.Key.PartyName, g.Count(), g.Sum(x => x.NetAmount),
                    pending.Where(p => p.PartyCode == g.Key.PartyCode).Sum(p => p.PendingQuantity)))
                .OrderByDescending(x => x.NetOrderValue).ThenBy(x => x.Customer).Take(5).ToList();
            DashboardTopCustomersGrid.ItemsSource = customers;

            var procurement = new ProcurementService();
            var purchases = procurement.GetPurchaseOrders();
            var suppliers = purchases.GroupBy(x => new { x.SupplierCode, x.SupplierName })
                .Select(g => new DashboardTopSupplierRow(g.Key.SupplierName, g.Count(), g.Sum(x => x.OrderedLinesValue), g.Sum(x => x.PendingQuantity)))
                .OrderByDescending(x => x.RecordedPurchaseValue).ThenBy(x => x.Supplier).Take(5).ToList();
            DashboardTopSuppliersGrid.ItemsSource = suppliers;

            var dispatches = _dispatchService.GetRegister();
            var currentMonth = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
            var months = Enumerable.Range(0, 6).Select(offset => currentMonth.AddMonths(offset - 5)).ToList();
            var trends = months.Select(month => new DashboardMonthlyTrendRow(month.ToString("MMM yyyy", CultureInfo.InvariantCulture),
                sales.Count(x => x.OrderDate.Year == month.Year && x.OrderDate.Month == month.Month),
                sales.Where(x => x.OrderDate.Year == month.Year && x.OrderDate.Month == month.Month).Sum(x => x.NetAmount),
                purchases.Count(x => x.OrderDate.Year == month.Year && x.OrderDate.Month == month.Month),
                purchases.Where(x => x.OrderDate.Year == month.Year && x.OrderDate.Month == month.Month).Sum(x => x.OrderedLinesValue),
                dispatches.Count(x => x.DispatchDate.Year == month.Year && x.DispatchDate.Month == month.Month),
                dispatches.Where(x => x.DispatchDate.Year == month.Year && x.DispatchDate.Month == month.Month).Sum(x => x.TotalQuantity)))
                .ToList();
            DashboardMonthlyTrendGrid.ItemsSource = trends;
            var thisMonth = trends.LastOrDefault();
            var previousMonth = trends.Count > 1 ? trends[^2] : null;
            DashboardTrendSummaryText.Text = thisMonth is null ? "No monthly activity recorded."
                : previousMonth is null ? $"Current month: {thisMonth.Orders} orders; recorded order value {thisMonth.CustomerOrderValue:N2}."
                : $"Current month to date: {thisMonth.Orders} orders / {thisMonth.CustomerOrderValue:N2} order value; previous month: {previousMonth.Orders} orders / {previousMonth.CustomerOrderValue:N2}.";
        }
        catch (Exception ex)
        {
            DashboardTrendSummaryText.Text = "Management analytics could not be refreshed: " + ex.Message;
        }
    }

    private void RefreshDashboard_Click(object sender, RoutedEventArgs e)
    {
        LoadDashboard();
        LoadInventory();
        LoadSalesOrders();
        LoadDispatches();
    }

    private void ExportDashboardPending_Click(object sender, RoutedEventArgs e)
    {
        var rows = _dashboardService.GetOverview().PendingOrders;
        var csv = CsvExportService.ToCsv(
            new[] { "Order No.", "Order Date", "Party Code", "Party Name", "Status", "Pending Lines", "Age Days", "Required By" },
            rows.Select(x => new[] { x.OrderNumber, x.OrderDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                x.PartyCode, x.PartyName, x.Status, x.PendingLines.ToString(CultureInfo.InvariantCulture),
                x.AgeDays.ToString(CultureInfo.InvariantCulture), x.RequiredByDate?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) ?? "" }));
        SaveCsv(csv, "UnitFlow360-Dashboard-Pending-Orders");
    }

    private void ExportDashboardParties_Click(object sender, RoutedEventArgs e)
    {
        var rows = _dashboardService.GetOverview().PartyAgeing;
        var csv = CsvExportService.ToCsv(
            new[] { "Party Code", "Party Name", "Open Orders", "Pending Lines", "Oldest Order Date", "Oldest Age Days" },
            rows.Select(x => new[] { x.PartyCode, x.PartyName, x.OpenOrders.ToString(CultureInfo.InvariantCulture),
                x.PendingLines.ToString(CultureInfo.InvariantCulture), x.OldestOrderDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                x.OldestAgeDays.ToString(CultureInfo.InvariantCulture) }));
        SaveCsv(csv, "UnitFlow360-Dashboard-Customer-Summary");
    }
    private void LoadDispatches()
    {
        if (DispatchGrid is null) return;
        DispatchGrid.ItemsSource = _dispatchService.GetRegister();
    }

    private void RefreshDispatches_Click(object sender, RoutedEventArgs e) => LoadDispatches();

    private void NewDispatch_Click(object sender, RoutedEventArgs e)
    {
        var editor = new DispatchEditorWindow { Owner = this };
        if (editor.ShowDialog() == true)
        {
            LoadDispatches();
            LoadInventory();
            LoadSalesOrders();
            LoadItemLedger();
        }
    }

    private void TrackDispatchDelivery_Click(object sender, RoutedEventArgs e)
    {
        if (DispatchGrid.SelectedItem is not DispatchRegisterRow selected)
        {
            MessageBox.Show("Select a dispatch document to update its delivery status.", "UnitFlow360",
                MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        try
        {
            var window = new DispatchDeliveryWindow(_dispatchService, selected.DispatchNumber) { Owner = this };
            window.ShowDialog();
            LoadDispatches();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Unable to open delivery tracking",
                MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void PrintDispatchChallan_Click(object sender, RoutedEventArgs e)
    {
        if (DispatchGrid.SelectedItem is not DispatchRegisterRow selected)
        {
            MessageBox.Show("Select a dispatch document to preview its challan.", "UnitFlow360",
                MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        try
        {
            var data = _dispatchService.GetChallan(selected.DispatchNumber);
            new DispatchChallanWindow(data) { Owner = this }.ShowDialog();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Unable to open dispatch challan",
                MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void ExportDispatches_Click(object sender, RoutedEventArgs e)
    {
        var rows = _dispatchService.GetRegister();
        var csv = CsvExportService.ToCsv(
            new[] { "Dispatch No.", "Dispatch Date", "Party Code", "Party Name", "Transporter", "Vehicle", "LR / Bilty", "Lines", "Total Qty", "Status" },
            rows.Select(x => new[] { x.DispatchNumber, x.DispatchDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                x.PartyCode, x.PartyName, x.Transporter, x.VehicleNumber, x.LrNumber,
                x.LineCount.ToString(CultureInfo.InvariantCulture), x.TotalQuantity.ToString("0.###", CultureInfo.InvariantCulture), x.Status }));
        SaveCsv(csv, "UnitFlow360-Dispatch-Register");
    }

    private void LoadItems()
    {
        if (ItemsGrid is null) return;
        var status = (ItemStatusFilter.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "Active items";
        ItemsGrid.ItemsSource = _service.GetItems(ItemSearchBox?.Text, status);
    }

    private void LoadCategories()
    {
        if (CategoriesGrid is null) return;
        CategoriesGrid.ItemsSource = _service.GetCategories();
    }

    private void RefreshItems_Click(object sender, RoutedEventArgs e) => LoadItems();
    private void ItemSearch_TextChanged(object sender, TextChangedEventArgs e) => LoadItems();
    private void ItemStatusFilter_SelectionChanged(object sender, SelectionChangedEventArgs e) => LoadItems();

    private void NewItem_Click(object sender, RoutedEventArgs e)
    {
        var editor = new ItemEditorWindow { Owner = this };
        if (editor.ShowDialog() == true) LoadItems();
    }

    private void EditItem_Click(object sender, RoutedEventArgs e)
    {
        if (ItemsGrid.SelectedItem is not ItemListRow selected)
        {
            MessageBox.Show("Select an item to edit.", "UnitFlow360",
                MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        var editor = new ItemEditorWindow(selected.Id) { Owner = this };
        if (editor.ShowDialog() == true) LoadItems();
    }

    private void DeactivateItem_Click(object sender, RoutedEventArgs e)
    {
        if (ItemsGrid.SelectedItem is not ItemListRow selected)
        {
            MessageBox.Show("Select an item first.", "UnitFlow360",
                MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        if (selected.Status == "Inactive")
        {
            MessageBox.Show("This item is already inactive. Choose All items or Inactive items to review it.",
                "UnitFlow360", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        var answer = MessageBox.Show(
            $"Deactivate item {selected.Code} - {selected.Name}?\n\nThe item will remain in the database; it will not be permanently deleted.",
            "Confirm deactivation", MessageBoxButton.YesNo, MessageBoxImage.Question);

        if (answer != MessageBoxResult.Yes) return;
        try
        {
            _service.SetItemActive(selected.Id, false);
            LoadItems();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Unable to update item",
                MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void CategoriesGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (CategoriesGrid.SelectedItem is not CategoryListRow selected) return;
        _selectedCategoryId = selected.Id;
        CategoryFormTitle.Text = "Edit Category";
        CategoryNameBox.Text = selected.Name;
        CategoryDescriptionBox.Text = selected.Description ?? string.Empty;
        CategoryActiveCheck.IsChecked = selected.Status == "Active";
    }

    private void NewCategory_Click(object sender, RoutedEventArgs e)
    {
        _selectedCategoryId = null;
        CategoriesGrid.SelectedItem = null;
        CategoryFormTitle.Text = "Add Category";
        CategoryNameBox.Clear();
        CategoryDescriptionBox.Clear();
        CategoryActiveCheck.IsChecked = true;
    }

    private void SaveCategory_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            _service.SaveCategory(_selectedCategoryId, CategoryNameBox.Text,
                CategoryDescriptionBox.Text, CategoryActiveCheck.IsChecked == true);
            LoadCategories();
            LoadItems();
            NewCategory_Click(sender, e);
            MessageBox.Show("Category saved successfully.", "UnitFlow360",
                MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Unable to save category",
                MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }


    private void LoadParties()
    {
        if (PartiesGrid is null) return;
        var all = (PartyStatusFilter.SelectedItem as ComboBoxItem)?.Content?.ToString() == "All parties";
        PartiesGrid.ItemsSource = _partyService.GetParties(PartySearchBox?.Text, all);
    }

    private void LoadSuppliers()
    {
        if (SuppliersGrid is null) return;
        var all = (SupplierStatusFilter.SelectedItem as ComboBoxItem)?.Content?.ToString() == "All suppliers";
        SuppliersGrid.ItemsSource = _partyService.GetSuppliers(SupplierSearchBox?.Text, all);
    }

    private void PartySearch_TextChanged(object sender, TextChangedEventArgs e) => LoadParties();
    private void PartyStatus_SelectionChanged(object sender, SelectionChangedEventArgs e) => LoadParties();
    private void RefreshParties_Click(object sender, RoutedEventArgs e) => LoadParties();
    private void SupplierSearch_TextChanged(object sender, TextChangedEventArgs e) => LoadSuppliers();
    private void SupplierStatus_SelectionChanged(object sender, SelectionChangedEventArgs e) => LoadSuppliers();
    private void RefreshSuppliers_Click(object sender, RoutedEventArgs e) => LoadSuppliers();

    private void NewParty_Click(object sender, RoutedEventArgs e)
    {
        if (new PartyEditorWindow { Owner = this }.ShowDialog() == true) LoadParties();
    }

    private void EditParty_Click(object sender, RoutedEventArgs e)
    {
        if (PartiesGrid.SelectedItem is not Party party)
        {
            MessageBox.Show("Select a customer / party to edit.", "UnitFlow360", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }
        if (new PartyEditorWindow(party) { Owner = this }.ShowDialog() == true) LoadParties();
    }

    private void NewSupplier_Click(object sender, RoutedEventArgs e)
    {
        if (new SupplierEditorWindow { Owner = this }.ShowDialog() == true) LoadSuppliers();
    }

    private void EditSupplier_Click(object sender, RoutedEventArgs e)
    {
        if (SuppliersGrid.SelectedItem is not Supplier supplier)
        {
            MessageBox.Show("Select a supplier to edit.", "UnitFlow360", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }
        if (new SupplierEditorWindow(supplier) { Owner = this }.ShowDialog() == true) LoadSuppliers();
    }

    private void ItemsGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        // Selection is used by the Edit and Deactivate actions.
    }
}