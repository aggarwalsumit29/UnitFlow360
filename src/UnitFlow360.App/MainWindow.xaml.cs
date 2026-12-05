using System.Windows;
using System.Windows.Controls;
using UnitFlow360.Infrastructure.Services;

namespace UnitFlow360.App;

public partial class MainWindow : Window
{
    private readonly ItemMasterService _service = new();
    private int? _selectedCategoryId;

    public MainWindow()
    {
        InitializeComponent();
        LoadItems();
        LoadCategories();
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

    private void ItemsGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        // Selection is used by the Edit and Deactivate actions.
    }
}