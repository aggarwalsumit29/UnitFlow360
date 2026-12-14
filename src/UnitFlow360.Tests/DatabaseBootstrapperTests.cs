using Microsoft.Data.Sqlite;
using UnitFlow360.Infrastructure.Data;
using Xunit;

namespace UnitFlow360.Tests;

public sealed class DatabaseBootstrapperTests
{
    [Fact]
    public void Clean_database_applies_full_release_1_schema_and_migrations_are_idempotent()
    {
        var directory = Path.Combine(Path.GetTempPath(), "UnitFlow360-MigrationTests-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        var database = Path.Combine(directory, "unitflow360.db");
        try
        {
            DatabaseBootstrapper.InitializeDatabase(database);
            DatabaseBootstrapper.InitializeDatabase(database);

            using var connection = new SqliteConnection($"Data Source={database};Mode=ReadOnly;Pooling=False");
            connection.Open();
            using var command = connection.CreateCommand();
            command.CommandText = "SELECT COUNT(*) FROM sqlite_master WHERE type = 'table' AND name = $name;";
            var requiredTables = new[]
            {
                "Items",
                "SalesOrders",
                "StockMovements",
                "DispatchDocuments",
                "PackingDocuments",
                "DispatchStatusUpdates",
                "GoodsReceipts",
                "SupplierMaterialReturns",
                "PartyMaterialReturns",
                "BillOfMaterials",
                "ProductionOrders",
                "ProductionExecutionDocuments",
                "ProductionExecutionLines",
                "__EFMigrationsHistory"
            };

            foreach (var table in requiredTables)
            {
                command.Parameters.Clear();
                command.Parameters.AddWithValue("$name", table);
                Assert.Equal(1L, (long)command.ExecuteScalar()!);
            }

            command.CommandText = "SELECT COUNT(*) FROM __EFMigrationsHistory;";
            command.Parameters.Clear();
            Assert.True((long)command.ExecuteScalar()! >= 10);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }
}
