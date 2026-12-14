using Microsoft.Data.Sqlite;
using UnitFlow360.Infrastructure.Services;
using Xunit;

namespace UnitFlow360.Tests;

public sealed class DatabaseBackupServiceTests
{
    private static void CreateDatabase(string path, string value)
    {
        using var connection = new SqliteConnection($"Data Source={path};Pooling=False");
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = "CREATE TABLE Inventory (Id INTEGER PRIMARY KEY, Value TEXT NOT NULL); INSERT INTO Inventory (Id, Value) VALUES (1, $value);";
        command.Parameters.AddWithValue("$value", value);
        command.ExecuteNonQuery();
    }

    private static string ReadValue(string path)
    {
        using var connection = new SqliteConnection($"Data Source={path};Mode=ReadOnly;Pooling=False");
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT Value FROM Inventory WHERE Id = 1;";
        return (string)command.ExecuteScalar()!;
    }

    [Fact]
    public void Backup_and_restore_preserve_data_and_create_pre_restore_safety_copy()
    {
        var directory = Path.Combine(Path.GetTempPath(), "UnitFlow360-BackupTests-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try
        {
            var database = Path.Combine(directory, "unitflow360.db");
            var backup = Path.Combine(directory, "manual-backup.db");
            CreateDatabase(database, "before backup");

            var service = new DatabaseBackupService(database, () => { });
            Assert.Equal(backup, service.BackupDatabase(backup));
            Assert.Equal("before backup", ReadValue(backup));

            using (var connection = new SqliteConnection($"Data Source={database};Pooling=False"))
            {
                connection.Open();
                using var command = connection.CreateCommand();
                command.CommandText = "UPDATE Inventory SET Value = 'after backup' WHERE Id = 1;";
                command.ExecuteNonQuery();
            }

            var safetyBackup = service.RestoreDatabase(backup);

            Assert.Equal("before backup", ReadValue(database));
            Assert.False(string.IsNullOrWhiteSpace(safetyBackup));
            Assert.True(File.Exists(safetyBackup));
            Assert.Equal("after backup", ReadValue(safetyBackup));
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public void Invalid_backup_is_rejected_without_changing_current_database()
    {
        var directory = Path.Combine(Path.GetTempPath(), "UnitFlow360-BackupTests-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try
        {
            var database = Path.Combine(directory, "unitflow360.db");
            var invalidBackup = Path.Combine(directory, "invalid-backup.db");
            CreateDatabase(database, "keep current data");
            File.WriteAllText(invalidBackup, "this is not a SQLite database");

            var service = new DatabaseBackupService(database, () => { });
            Assert.Throws<SqliteException>(() => service.RestoreDatabase(invalidBackup));
            Assert.Equal("keep current data", ReadValue(database));
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public void Restore_migration_failure_rolls_back_to_pre_restore_database()
    {
        var directory = Path.Combine(Path.GetTempPath(), "UnitFlow360-BackupTests-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try
        {
            var database = Path.Combine(directory, "unitflow360.db");
            var backup = Path.Combine(directory, "manual-backup.db");
            CreateDatabase(database, "before backup");
            var service = new DatabaseBackupService(database, () => { });
            service.BackupDatabase(backup);

            using (var connection = new SqliteConnection($"Data Source={database};Pooling=False"))
            {
                connection.Open();
                using var command = connection.CreateCommand();
                command.CommandText = "UPDATE Inventory SET Value = 'keep this version' WHERE Id = 1;";
                command.ExecuteNonQuery();
            }

            var failingService = new DatabaseBackupService(database,
                () => throw new InvalidOperationException("simulated migration failure"));
            Assert.Throws<InvalidOperationException>(() => failingService.RestoreDatabase(backup));
            Assert.Equal("keep this version", ReadValue(database));
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public void Active_database_cannot_be_selected_as_its_own_backup()
    {
        var directory = Path.Combine(Path.GetTempPath(), "UnitFlow360-BackupTests-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try
        {
            var database = Path.Combine(directory, "unitflow360.db");
            CreateDatabase(database, "current");
            var service = new DatabaseBackupService(database, () => { });
            Assert.Throws<InvalidOperationException>(() => service.BackupDatabase(database));
            Assert.Throws<InvalidOperationException>(() => service.RestoreDatabase(database));
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }
}
