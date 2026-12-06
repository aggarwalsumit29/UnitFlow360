using Microsoft.Data.Sqlite;
using UnitFlow360.Infrastructure.Data;

namespace UnitFlow360.Infrastructure.Services;

public sealed record DatabaseIntegrityResult(bool IsHealthy, string IntegrityResult, int ForeignKeyViolations, string DatabasePath);

public sealed class DatabaseMaintenanceService
{
    public string CreateBackup(string destinationPath)
    {
        if (string.IsNullOrWhiteSpace(destinationPath))
            throw new InvalidOperationException("Choose a backup file path.");

        var sourcePath = DatabaseBootstrapper.GetDatabasePath();
        var fullDestinationPath = Path.GetFullPath(destinationPath);
        var folder = Path.GetDirectoryName(fullDestinationPath);
        if (!string.IsNullOrWhiteSpace(folder))
            Directory.CreateDirectory(folder);

        BackupDatabaseFile(sourcePath, fullDestinationPath);

        var result = CheckIntegrity(fullDestinationPath);
        if (!result.IsHealthy)
            throw new InvalidOperationException("Backup was created but failed integrity checks: " + result.IntegrityResult);

        return fullDestinationPath;
    }

    public string RestoreBackup(string backupPath)
    {
        if (string.IsNullOrWhiteSpace(backupPath))
            throw new InvalidOperationException("Choose a backup file.");

        var backup = CheckIntegrity(backupPath);
        if (!backup.IsHealthy)
            throw new InvalidOperationException("Selected backup failed integrity checks and cannot be restored.");

        var current = DatabaseBootstrapper.GetDatabasePath();
        var safety = current + ".before-restore-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".bak";

        // Use SQLite's backup API so committed data in WAL files is included.
        CreateBackup(safety);

        try
        {
            BackupDatabaseFile(backupPath, current);
            var restored = CheckIntegrity(current);
            if (!restored.IsHealthy)
                throw new InvalidOperationException("Restored database failed integrity checks.");

            return safety;
        }
        catch
        {
            // Roll back through SQLite as well; a raw file copy may omit WAL data.
            BackupDatabaseFile(safety, current);
            throw;
        }
    }

    public DatabaseIntegrityResult CheckCurrentDatabase() =>
        CheckIntegrity(DatabaseBootstrapper.GetDatabasePath());

    public DatabaseIntegrityResult CheckIntegrity(string path)
    {
        if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
            throw new FileNotFoundException("Database or backup file not found.", path);

        using var connection = new SqliteConnection(new SqliteConnectionStringBuilder
        {
            DataSource = path,
            Mode = SqliteOpenMode.ReadOnly,
            ForeignKeys = true
        }.ToString());

        connection.Open();

        using var integrity = connection.CreateCommand();
        integrity.CommandText = "PRAGMA integrity_check;";
        var result = Convert.ToString(integrity.ExecuteScalar()) ?? "No result";

        using var foreign = connection.CreateCommand();
        foreign.CommandText = "PRAGMA foreign_key_check;";
        using var reader = foreign.ExecuteReader();
        var violations = 0;
        while (reader.Read())
            violations++;

        return new DatabaseIntegrityResult(
            string.Equals(result, "ok", StringComparison.OrdinalIgnoreCase) && violations == 0,
            result,
            violations,
            path);
    }

    private static void BackupDatabaseFile(string sourcePath, string destinationPath)
    {
        var sourceFullPath = Path.GetFullPath(sourcePath);
        var destinationFullPath = Path.GetFullPath(destinationPath);

        if (string.Equals(sourceFullPath, destinationFullPath, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("The source and destination database paths must be different.");

        var folder = Path.GetDirectoryName(destinationFullPath);
        if (!string.IsNullOrWhiteSpace(folder))
            Directory.CreateDirectory(folder);

        using var source = new SqliteConnection(new SqliteConnectionStringBuilder
        {
            DataSource = sourceFullPath,
            Mode = SqliteOpenMode.ReadOnly
        }.ToString());

        using var target = new SqliteConnection(new SqliteConnectionStringBuilder
        {
            DataSource = destinationFullPath,
            Mode = SqliteOpenMode.ReadWriteCreate
        }.ToString());

        source.Open();
        target.Open();
        source.BackupDatabase(target);
    }
}
