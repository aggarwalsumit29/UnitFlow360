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
        // A UI operation failed. Record full details and keep the main window alive
        // rather than terminating the entire application for a recoverable action.
        ShowRecoverableError(e.Exception, "An unexpected error occurred.");
        e.Handled = true;
    }

    public static void ShowRecoverableError(Exception exception, string userMessage)
    {
        var logPath = TryWriteExceptionLog(exception, "Recoverable UI error");
        var message = new StringBuilder(userMessage)
            .AppendLine()
            .AppendLine()
            .AppendLine(exception.GetBaseException().Message);

        if (logPath is not null)
            message.AppendLine().Append("Technical details saved to: ").Append(logPath);
        else
            message.AppendLine().Append("The diagnostic log could not be written.");

        MessageBox.Show(message.ToString(), "UnitFlow360 - Operation not completed",
            MessageBoxButton.OK, MessageBoxImage.Warning);
    }

    private static void ShowStartupError(Exception exception)
    {
        var logPath = TryWriteExceptionLog(exception, "Startup failure");
        var message = new StringBuilder()
            .AppendLine("UnitFlow360 could not start.")
            .AppendLine()
            .AppendLine(exception.GetBaseException().Message);

        if (logPath is not null)
            message.AppendLine().Append("Diagnostic log: ").Append(logPath);
        else
            message.AppendLine().Append("The diagnostic log could not be written.");

        MessageBox.Show(message.ToString(), "UnitFlow360 startup error",
            MessageBoxButton.OK, MessageBoxImage.Error);
    }

    private static string? TryWriteExceptionLog(Exception exception, string category)
    {
        try
        {
            var directory = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "UnitFlow360", "Logs");
            Directory.CreateDirectory(directory);

            var path = Path.Combine(directory, "application.log");
            File.AppendAllText(path,
                $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss zzz}] {category}{Environment.NewLine}{exception}{Environment.NewLine}{new string('-', 80)}{Environment.NewLine}",
                new UTF8Encoding(false));
            return path;
        }
        catch
        {
            return null;
        }
    }
}