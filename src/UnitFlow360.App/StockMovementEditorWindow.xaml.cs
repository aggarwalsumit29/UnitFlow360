using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using UnitFlow360.Infrastructure.Services;

namespace UnitFlow360.App;

public partial class StockMovementEditorWindow : Window
{
    private readonly InventoryService _service = new();

    public StockMovementEditorWindow()
    {
        InitializeComponent();
        ItemBox.ItemsSource = _service.GetActiveItems();
        if (ItemBox.Items.Count > 0) ItemBox.SelectedIndex = 0;
        MovementDatePicker.SelectedDate = DateTime.Today;
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            if (ItemBox.SelectedValue is not int itemId)
                throw new InvalidOperationException("Select an active item.");
            if (!decimal.TryParse(QuantityBox.Text.Trim(), NumberStyles.Number,
                    CultureInfo.CurrentCulture, out var quantity) || quantity <= 0)
                throw new InvalidOperationException("Enter a valid quantity greater than zero.");

            var selected = (MovementTypeBox.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "";
            var type = selected switch
            {
                "Adjustment (increase)" => "Adjustment",
                "Adjustment (decrease)" => "AdjustmentOut",
                _ => selected
            };
            var number = _service.PostMovement(type, MovementDatePicker.SelectedDate ?? DateTime.Today,
                new[] { (itemId, quantity) }, ReferenceBox.Text, NotesBox.Text);
            MessageBox.Show($"Stock movement {number} has been posted.", "UnitFlow360",
                MessageBoxButton.OK, MessageBoxImage.Information);
            DialogResult = true;
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Unable to post stock movement",
                MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }
}