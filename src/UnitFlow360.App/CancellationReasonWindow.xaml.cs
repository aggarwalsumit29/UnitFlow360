using System.Windows;
using UnitFlow360.Infrastructure.Services;

namespace UnitFlow360.App;

public partial class CancellationReasonWindow : Window
{
    public string CancellationReason { get; private set; } = "";

    public CancellationReasonWindow(string orderNumber)
    {
        InitializeComponent();
        HeadingText.Text = "Cancel order " + orderNumber;
        ReasonBox.Focus();
    }

    private void Confirm_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            CancellationReason = SalesOrderService.NormalizeCancellationReason(ReasonBox.Text);
            if (MessageBox.Show("Cancel this order and release any remaining stock reservation?",
                    "Confirm cancellation", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes)
                return;
            DialogResult = true;
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Cancellation reason required",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            ReasonBox.Focus();
        }
    }
}