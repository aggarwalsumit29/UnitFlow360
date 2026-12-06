using System.Globalization;
using System.Windows;
using UnitFlow360.Infrastructure.Services;

namespace UnitFlow360.App;

public partial class ItemEditorWindow : Window
{
    private readonly ItemMasterService _service = new();
    private readonly int? _itemId;

    public ItemEditorWindow(int? itemId = null)
    {
        InitializeComponent();
        _itemId = itemId;
        HeadingText.Text = itemId.HasValue ? "Edit Item" : "New Item";
        CategoryBox.ItemsSource = _service.GetActiveCategories();
        PreferredSupplierBox.ItemsSource = _service.GetActiveSuppliers();
        if (itemId.HasValue)
        {
            var item = _service.GetItem(itemId.Value);
            if (item is null)
            {
                MessageBox.Show("The selected item could not be found.", "UnitFlow360",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                DialogResult = false;
                return;
            }
            CodeBox.Text = item.Code;
            NameBox.Text = item.Name;
            CategoryBox.SelectedValue = item.CategoryId;
            UnitBox.Text = item.UnitOfMeasure;
            DescriptionBox.Text = item.Description ?? string.Empty;
            ReorderLevelBox.Text = item.ReorderLevel.ToString(CultureInfo.CurrentCulture);
            TargetStockLevelBox.Text = item.TargetStockLevel.ToString(CultureInfo.CurrentCulture);
            PreferredSupplierBox.SelectedValue = item.PreferredSupplierId;
        }
        else if (CategoryBox.Items.Count > 0) CategoryBox.SelectedIndex = 0;
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            if (CategoryBox.SelectedValue is not int categoryId)
                throw new InvalidOperationException("Please create and select an active category first.");
            if (!decimal.TryParse(ReorderLevelBox.Text, NumberStyles.Number, CultureInfo.CurrentCulture, out var reorder))
                throw new InvalidOperationException("Enter a valid reorder level.");
            if (!decimal.TryParse(TargetStockLevelBox.Text, NumberStyles.Number, CultureInfo.CurrentCulture, out var target))
                throw new InvalidOperationException("Enter a valid target stock level.");
            _service.SaveItem(_itemId, CodeBox.Text, NameBox.Text, categoryId,
                UnitBox.Text, DescriptionBox.Text, reorder, target, PreferredSupplierBox.SelectedValue is int supplierId ? supplierId : null);
            DialogResult = true;
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Unable to save item", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }
}