using System.IO;
using System.Windows;
using Microsoft.Win32;
using UnitFlow360.Infrastructure.Data;
using UnitFlow360.Infrastructure.Services;

namespace UnitFlow360.App;

public partial class BackupRestoreWindow : Window
{
    private readonly DatabaseBackupService _service = new();

    public BackupRestoreWindow()
    {
        InitializeComponent();
        DatabasePathText.Text = DatabaseBootstrapper.GetDatabasePath();
    }

    private void Backup_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var backupDirectory = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "UnitFlow360", "Backups");
            Directory.CreateDirectory(backupDirectory);
            var dialog = new SaveFileDialog
            {
                Title = "Save UnitFlow360 database backup",
                Filter = "SQLite database backup (*.db)|*.db",
                DefaultExt = ".db",
                AddExtension = true,
                OverwritePrompt = true,
                InitialDirectory = backupDirectory,
                FileName = $"UnitFlow360-Backup-{DateTime.Now:yyyyMMdd-HHmmss}.db"
            };
            if (dialog.ShowDialog(this) != true) return;

            var path = _service.BackupDatabase(dialog.FileName);
            StatusText.Text = $"Backup completed and verified: {path}";
            MessageBox.Show($"Database backup created successfully.\n\n{path}",
                "UnitFlow360 Backup", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            App.ShowRecoverableError(ex, "The database backup could not be completed.");
        }
    }

    private void Restore_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Title = "Select a UnitFlow360 database backup",
            Filter = "SQLite database backup (*.db)|*.db",
            CheckFileExists = true,
            Multiselect = false
        };
        if (dialog.ShowDialog(this) != true) return;

        var confirm = MessageBox.Show(
            "Restoring replaces the current UnitFlow360 database with the selected backup.\n\n" +
            "A safety copy of the current database will be saved automatically.\n\nContinue?",
            "Confirm database restore", MessageBoxButton.YesNo, MessageBoxImage.Warning);
        if (confirm != MessageBoxResult.Yes) return;

        try
        {
            var safetyBackup = _service.RestoreDatabase(dialog.FileName);
            var message = string.IsNullOrWhiteSpace(safetyBackup)
                ? "The selected backup has been restored."
                : $"The selected backup has been restored.\n\nPrevious database safety copy:\n{safetyBackup}";
            MessageBox.Show(message + "\n\nUnitFlow360 will now close. Reopen it to load the restored data.",
                "UnitFlow360 Restore", MessageBoxButton.OK, MessageBoxImage.Information);
            Application.Current.Shutdown();
        }
        catch (Exception ex)
        {
            App.ShowRecoverableError(ex, "The restore did not complete. The previous database was preserved when possible.");
        }
    }

    private void Close_Click(object sender, RoutedEventArgs e) => Close();
}
