using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Threading;
using UnitFlow360.Infrastructure.Data;

namespace UnitFlow360.App;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        DispatcherUnhandledException += OnDispatcherUnhandledException;

        try
        {
            DatabaseBootstrapper.InitializeDatabase();

            // Create the main window explicitly so constructor/startup failures are
            // caught here instead of silently closing before the UI is shown.
            var mainWindow = new MainWindow();
            MainWindow = mainWindow;
            mainWindow.Show();
        }
        catch (Exception ex)
        {
            ShowStartupError(ex);
            Shutdown(1);
        }
    }

    private void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        ShowStartupError(e.Exception);
        e.Handled = true;
        Shutdown(1);
    }

    private static void ShowStartupError(Exception exception)
    {
        var logPath = TryWriteStartupLog(exception);
        var message = new StringBuilder()
            .AppendLine("UnitFlow360 could not start.")
            .AppendLine()
            .AppendLine(exception.GetBaseException().Message);

        if (logPath is not null)
        {
            message.AppendLine().Append("Diagnostic log: ").Append(logPath);
        }
        else
        {
            message.AppendLine().Append("The diagnostic log could not be written.");
        }

        MessageBox.Show(
            message.ToString(),
            "UnitFlow360 startup error",
            MessageBoxButton.OK,
            MessageBoxImage.Error);
    }

    private static string? TryWriteStartupLog(Exception exception)
    {
        try
        {
            var directory = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "UnitFlow360",
                "Logs");
            Directory.CreateDirectory(directory);

            var path = Path.Combine(directory, "startup.log");
            File.AppendAllText(
                path,
                $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss zzz}] Startup failure{Environment.NewLine}{exception}{Environment.NewLine}{new string('-', 80)}{Environment.NewLine}",
                new UTF8Encoding(false));
            return path;
        }
        catch
        {
            return null;
        }
    }
}
