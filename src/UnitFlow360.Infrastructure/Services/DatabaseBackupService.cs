using Microsoft.Data.Sqlite;
using UnitFlow360.Infrastructure.Data;

namespace UnitFlow360.Infrastructure.Services;

/// <summary>
/// Creates consistent SQLite backups and restores them with a pre-restore safety copy.
/// </summary>
public sealed class DatabaseBackupService
{
    private readonly string _databasePath;
    private readonly Action? _initializeDatabase;

    public DatabaseBackupService()
        : this(DatabaseBootstrapper.GetDatabasePath(), DatabaseBootstrapper.InitializeDatabase) { }

    public DatabaseBackupService(string databasePath, Action? initializeDatabase = null)
    {
        if (string.IsNullOrWhiteSpace(databasePath))
            throw new ArgumentException("A database path is required.", nameof(databasePath));
        _databasePath = Path.GetFullPath(databasePath);
        _initializeDatabase = initializeDatabase;
    }

    public string BackupDatabase(string destinationPath)
    {
        if (string.IsNullOrWhiteSpace(destinationPath))
            throw new ArgumentException("Choose a destination for the backup.", nameof(destinationPath));
        if (!File.Exists(_databasePath))
            throw new FileNotFoundException("The UnitFlow360 database does not exist yet.", _databasePath);

        var destination = Path.GetFullPath(destinationPath);
        EnsureDifferentFile(destination);
        BackupDatabaseFile(_databasePath, destination);
        ValidateDatabaseFile(destination);
        return destination;
    }

    /// <summary>
    /// Validates the selected backup, preserves the current database, replaces it, then applies migrations.
    /// If migration fails, the pre-restore database is copied back before the error is returned.
    /// </summary>
    public string RestoreDatabase(string backupPath)
    {
        if (string.IsNullOrWhiteSpace(backupPath))
            throw new ArgumentException("Choose a backup file to restore.", nameof(backupPath));
        var backup = Path.GetFullPath(backupPath);
        if (!File.Exists(backup))
            throw new FileNotFoundException("The selected backup file could not be found.", backup);
        EnsureDifferentFile(backup);
        ValidateDatabaseFile(backup);

        var directory = Path.GetDirectoryName(_databasePath)
            ?? throw new InvalidOperationException("The database directory could not be determined.");
        Directory.CreateDirectory(directory);
        var backupDirectory = Path.Combine(directory, "Backups");
        Directory.CreateDirectory(backupDirectory);
        var safetyBackup = Path.Combine(backupDirectory,
            $"PreRestore-{DateTime.UtcNow:yyyyMMdd-HHmmssfff}.db");
        var temporaryDatabase = Path.Combine(directory, $"restore-{Guid.NewGuid():N}.tmp.db");

        if (File.Exists(_databasePath))
        {
            BackupDatabaseFile(_databasePath, safetyBackup);
            ValidateDatabaseFile(safetyBackup);
        }

        try
        {
            BackupDatabaseFile(backup, temporaryDatabase);
            ValidateDatabaseFile(temporaryDatabase);
            DeleteSidecars(_databasePath);
            File.Move(temporaryDatabase, _databasePath, overwrite: true);

            try
            {
                _initializeDatabase?.Invoke();
            }
            catch
            {
                if (File.Exists(safetyBackup))
                {
                    DeleteSidecars(_databasePath);
                    File.Copy(safetyBackup, _databasePath, overwrite: true);
                }
                throw;
            }

            return File.Exists(safetyBackup) ? safetyBackup : string.Empty;
        }
        finally
        {
            if (File.Exists(temporaryDatabase))
                File.Delete(temporaryDatabase);
        }
    }

    private void EnsureDifferentFile(string otherPath)
    {
        if (string.Equals(_databasePath, otherPath, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("The backup file cannot be the active UnitFlow360 database.");
    }

    private static void BackupDatabaseFile(string sourcePath, string destinationPath)
    {
        var destinationDirectory = Path.GetDirectoryName(destinationPath);
        if (!string.IsNullOrWhiteSpace(destinationDirectory))
            Directory.CreateDirectory(destinationDirectory);
        if (File.Exists(destinationPath))
            File.Delete(destinationPath);

        var sourceConnectionString = new SqliteConnectionStringBuilder
        {
            DataSource = sourcePath,
            Mode = SqliteOpenMode.ReadWrite,
            Cache = SqliteCacheMode.Shared,
            ForeignKeys = true,
            Pooling = false
        }.ToString();
        var destinationConnectionString = new SqliteConnectionStringBuilder
        {
            DataSource = destinationPath,
            Mode = SqliteOpenMode.ReadWriteCreate,
            Cache = SqliteCacheMode.Shared,
            ForeignKeys = true,
            Pooling = false
        }.ToString();

        using var source = new SqliteConnection(sourceConnectionString);
        using var destination = new SqliteConnection(destinationConnectionString);
        source.Open();
        destination.Open();
        source.BackupDatabase(destination);
    }

    private static void ValidateDatabaseFile(string path)
    {
        var connectionString = new SqliteConnectionStringBuilder
        {
            DataSource = path,
            Mode = SqliteOpenMode.ReadOnly,
            ForeignKeys = true,
            Pooling = false
        }.ToString();
        using var connection = new SqliteConnection(connectionString);
        connection.Open();

        using (var integrity = connection.CreateCommand())
        {
            integrity.CommandText = "PRAGMA integrity_check;";
            var result = integrity.ExecuteScalar()?.ToString();
            if (!string.Equals(result, "ok", StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException($"SQLite integrity check failed for the selected database: {result ?? "no result"}.");
        }

        using (var foreignKeys = connection.CreateCommand())
        {
            foreignKeys.CommandText = "PRAGMA foreign_key_check;";
            using var reader = foreignKeys.ExecuteReader();
            if (reader.Read())
                throw new InvalidDataException("The selected database contains broken foreign-key references.");
        }
    }

    private static void DeleteSidecars(string databasePath)
    {
        foreach (var suffix in new[] { "-wal", "-shm" })
        {
            var sidecar = databasePath + suffix;
            if (File.Exists(sidecar))
                File.Delete(sidecar);
        }
    }
}
