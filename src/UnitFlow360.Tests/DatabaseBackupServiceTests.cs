using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using UnitFlow360.Core.Entities;
using UnitFlow360.Infrastructure.Data;
using UnitFlow360.Infrastructure.Services;
using Xunit;

namespace UnitFlow360.Tests;

public sealed class DatabaseBackupServiceTests
{
    [Fact]
    public void Backup_and_restore_preserve_database_and_create_pre_restore_safety_copy()
    {
        var directory = Path.Combine(Path.GetTempPath(), "UnitFlow360-BackupTests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try
        {
            var databasePath = Path.Combine(directory, "unitflow360.db");
            var options = new DbContextOptionsBuilder<UnitFlow360DbContext>()
                .UseSqlite($"Data Source={databasePath};Foreign Keys=True").Options;

            using (var db = new UnitFlow360DbContext(options))
            {
                db.Database.Migrate();
                db.ItemCategories.Add(new ItemCategory { Name = "Original Category" });
                db.SaveChanges();
            }

            var service = new DatabaseBackupService(() => databasePath);
            var backupPath = Path.Combine(directory, "manual-backup.db");
            Assert.Equal(backupPath, service.CreateBackup(backupPath));

            using (var db = new UnitFlow360DbContext(options))
            {
                db.ItemCategories.Add(new ItemCategory { Name = "Later Category" });
                db.SaveChanges();
            }

            var restore = service.RestoreBackup(backupPath);

            using (var verify = new UnitFlow360DbContext(options))
            {
                var names = verify.ItemCategories.OrderBy(x => x.Name).Select(x => x.Name).ToList();
                Assert.Equal(new[] { "Original Category" }, names);
            }

            Assert.True(File.Exists(restore.SafetyBackupPath));
            using var safety = new SqliteConnection(new SqliteConnectionStringBuilder
            {
                DataSource = restore.SafetyBackupPath,
                Mode = SqliteOpenMode.ReadOnly
            }.ToString());
            safety.Open();
            using var command = safety.CreateCommand();
            command.CommandText = "SELECT COUNT(*) FROM ItemCategories;";
            Assert.Equal(2L, (long)command.ExecuteScalar()!);
        }
        finally
        {
            try { Directory.Delete(directory, recursive: true); }
            catch { /* Best-effort cleanup for Windows file handles. */ }
        }
    }

    [Fact]
    public void Restore_rejects_invalid_backup_before_changing_live_database()
    {
        var directory = Path.Combine(Path.GetTempPath(), "UnitFlow360-BackupTests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try
        {
            var databasePath = Path.Combine(directory, "unitflow360.db");
            var options = new DbContextOptionsBuilder<UnitFlow360DbContext>()
                .UseSqlite($"Data Source={databasePath};Foreign Keys=True").Options;
            using (var db = new UnitFlow360DbContext(options))
            {
                db.Database.Migrate();
                db.ItemCategories.Add(new ItemCategory { Name = "Keep This Data" });
                db.SaveChanges();
            }

            var invalidBackup = Path.Combine(directory, "invalid-backup.db");
            File.WriteAllText(invalidBackup, "not a SQLite database");
            var service = new DatabaseBackupService(() => databasePath);

            Assert.Throws<SqliteException>(() => service.RestoreBackup(invalidBackup));

            using var verify = new UnitFlow360DbContext(options);
            Assert.Equal("Keep This Data", verify.ItemCategories.Single().Name);
            Assert.Empty(Directory.GetFiles(directory, "*pre-restore*"));
        }
        finally
        {
            try { Directory.Delete(directory, recursive: true); }
            catch { }
        }
    }
    [Fact]
    public void Restore_rejects_unrelated_but_valid_SQLite_database()
    {
        var directory = Path.Combine(Path.GetTempPath(), "UnitFlow360-BackupTests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try
        {
            var databasePath = Path.Combine(directory, "unitflow360.db");
            var options = new DbContextOptionsBuilder<UnitFlow360DbContext>()
                .UseSqlite($"Data Source={databasePath};Foreign Keys=True").Options;
            using (var db = new UnitFlow360DbContext(options))
            {
                db.Database.Migrate();
                db.ItemCategories.Add(new ItemCategory { Name = "Existing UnitFlow Data" });
                db.SaveChanges();
            }

            var unrelatedPath = Path.Combine(directory, "unrelated.db");
            using (var unrelated = new SqliteConnection($"Data Source={unrelatedPath}"))
            {
                unrelated.Open();
                using var command = unrelated.CreateCommand();
                command.CommandText = "CREATE TABLE RandomData (Id INTEGER PRIMARY KEY);";
                command.ExecuteNonQuery();
            }

            var service = new DatabaseBackupService(() => databasePath);
            Assert.Throws<InvalidDataException>(() => service.RestoreBackup(unrelatedPath));

            using var verify = new UnitFlow360DbContext(options);
            Assert.Equal("Existing UnitFlow Data", verify.ItemCategories.Single().Name);
            Assert.Empty(Directory.GetFiles(directory, "*pre-restore*"));
        }
        finally
        {
            try { Directory.Delete(directory, recursive: true); }
            catch { }
        }
    }

}
