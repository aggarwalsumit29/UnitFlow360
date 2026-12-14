using Microsoft.Data.Sqlite;

namespace UnitFlow360.Infrastructure.Services;

public sealed record DatabaseRestoreResult(string SafetyBackupPath);

/// <summary>
/// Creates consistent SQLite backups and restores only from verified backup files.
/// A pre-restore copy is always retained beside the live database.
/// </summary>
public sealed class DatabaseBackupService
{
    private readonly Func<string> _databasePathFactory;

    public DatabaseBackupService() : this(DatabaseBootstrapperPath) { }

    public DatabaseBackupService(Func<string> databasePathFactory)
        => _databasePathFactory = databasePathFactory ?? throw new ArgumentNullException(nameof(databasePathFactory));

    public string CreateBackup(string destinationPath)
    {
        if (string.IsNullOrWhiteSpace(destinationPath))
            throw new ArgumentException("Choose a destination for the backup.", nameof(destinationPath));

        var databasePath = Path.GetFullPath(_databasePathFactory());
        var backupPath = Path.GetFullPath(destinationPath);
        if (string.Equals(databasePath, backupPath, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("The backup destination cannot be the live database file.");
        if (!File.Exists(databasePath))
            throw new FileNotFoundException("The UnitFlow360 database could not be found.", databasePath);
        if (File.Exists(backupPath))
            throw new IOException("A file already exists at the selected backup location. Choose a different file name.");

        var directory = Path.GetDirectoryName(backupPath);
        if (string.IsNullOrWhiteSpace(directory))
            throw new InvalidOperationException("The backup destination folder is invalid.");
        Directory.CreateDirectory(directory);

        using var source = OpenConnection(databasePath, SqliteOpenMode.ReadWrite);
        source.Open();
        using (var checkpoint = source.CreateCommand())
        {
            checkpoint.CommandText = "PRAGMA wal_checkpoint(FULL);";
            checkpoint.ExecuteNonQuery();
        }

        using var destination = OpenConnection(backupPath, SqliteOpenMode.ReadWriteCreate);
        destination.Open();
        source.BackupDatabase(destination);
        EnsureIntegrity(destination);
        return backupPath;
    }

    public DatabaseRestoreResult RestoreBackup(string backupFilePath)
    {
        if (string.IsNullOrWhiteSpace(backupFilePath))
            throw new ArgumentException("Choose a backup file to restore.", nameof(backupFilePath));

        var databasePath = Path.GetFullPath(_databasePathFactory());
        var backupPath = Path.GetFullPath(backupFilePath);
        if (string.Equals(databasePath, backupPath, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("The selected file is already the live database.");
        if (!File.Exists(backupPath))
            throw new FileNotFoundException("The selected backup file could not be found.", backupPath);
        if (!File.Exists(databasePath))
            throw new FileNotFoundException("The live UnitFlow360 database could not be found.", databasePath);

        // Validate the source before touching the live database.
        using (var verification = OpenConnection(backupPath, SqliteOpenMode.ReadOnly))
        {
            verification.Open();
            EnsureIntegrity(verification);
            EnsureUnitFlowDatabase(verification);
        }

        var safetyPath = BuildSafetyBackupPath(databasePath);
        CreateBackup(safetyPath);

        using var source = OpenConnection(backupPath, SqliteOpenMode.ReadOnly);
        source.Open();
        using var destination = OpenConnection(databasePath, SqliteOpenMode.ReadWrite);
        destination.Open();
        source.BackupDatabase(destination);
        EnsureIntegrity(destination);

        return new DatabaseRestoreResult(safetyPath);
    }

    private static string BuildSafetyBackupPath(string databasePath)
    {
        var directory = Path.GetDirectoryName(databasePath)!;
        var name = Path.GetFileNameWithoutExtension(databasePath);
        var timestamp = DateTime.Now.ToString("yyyyMMdd-HHmmss-fff");
        var candidate = Path.Combine(directory, $"{name}-pre-restore-{timestamp}.db");
        var suffix = 1;
        while (File.Exists(candidate))
            candidate = Path.Combine(directory, $"{name}-pre-restore-{timestamp}-{suffix++}.db");
        return candidate;
    }

    private static SqliteConnection OpenConnection(string path, SqliteOpenMode mode)
        => new(new SqliteConnectionStringBuilder { DataSource = path, Mode = mode, ForeignKeys = true }.ToString());

    private static void EnsureUnitFlowDatabase(SqliteConnection connection)
    {
        using var command = connection.CreateCommand();
        command.CommandText = @"SELECT COUNT(*) FROM sqlite_master
            WHERE type = 'table'
              AND name IN ('__EFMigrationsHistory', 'Items', 'StockMovements');";
        var requiredTables = Convert.ToInt32(command.ExecuteScalar());
        if (requiredTables != 3)
            throw new InvalidDataException("The selected file is a valid SQLite database but is not a compatible UnitFlow360 backup.");
    }

    private static void EnsureIntegrity(SqliteConnection connection)
    {
        using var command = connection.CreateCommand();
        command.CommandText = "PRAGMA integrity_check;";
        var result = command.ExecuteScalar()?.ToString();
        if (!string.Equals(result, "ok", StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("The SQLite database failed its integrity check. No restore was completed.");
    }

    private static string DatabaseBootstrapperPath()
        => UnitFlow360.Infrastructure.Data.DatabaseBootstrapper.GetDatabasePath();
}
