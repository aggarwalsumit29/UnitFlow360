using System.Windows;
using UnitFlow360.Infrastructure.Data;

namespace UnitFlow360.App;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        try
        {
            DatabaseBootstrapper.InitializeDatabase();
            base.OnStartup(e);
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"UnitFlow360 could not initialize its local database.\n\n{ex.Message}",
                "UnitFlow360 startup error",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
            Shutdown(1);
        }
    }
}
