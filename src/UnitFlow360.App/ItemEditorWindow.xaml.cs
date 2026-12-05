using System.Windows;
using UnitFlow360.Core.Entities;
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
        }
        else if (CategoryBox.Items.Count > 0)
        {
            CategoryBox.SelectedIndex = 0;
        }
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            if (CategoryBox.SelectedValue is not int categoryId)
            {
                MessageBox.Show("Please create and select an active category first.", "Validation",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            _service.SaveItem(_itemId, CodeBox.Text, NameBox.Text, categoryId,
                UnitBox.Text, DescriptionBox.Text);
            DialogResult = true;
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Unable to save item",
                MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }
}