using Microsoft.EntityFrameworkCore;

namespace UnitFlow360.Infrastructure.Data;

public static class DatabaseBootstrapper
{
    public static string GetDatabasePath()
    {
        var appData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        var dataDirectory = Path.Combine(appData, "UnitFlow360");
        Directory.CreateDirectory(dataDirectory);
        return Path.Combine(dataDirectory, "unitflow360.db");
    }

    public static UnitFlow360DbContext CreateDbContext()
        => CreateDbContext(GetDatabasePath());

    public static UnitFlow360DbContext CreateDbContext(string databasePath)
    {
        if (string.IsNullOrWhiteSpace(databasePath))
            throw new ArgumentException("A database path is required.", nameof(databasePath));
        var fullPath = Path.GetFullPath(databasePath);
        var directory = Path.GetDirectoryName(fullPath);
        if (!string.IsNullOrWhiteSpace(directory))
            Directory.CreateDirectory(directory);
        var options = new DbContextOptionsBuilder<UnitFlow360DbContext>()
            .UseSqlite($"Data Source={fullPath};Foreign Keys=True;Pooling=False")
            .Options;
        return new UnitFlow360DbContext(options);
    }

    public static void InitializeDatabase()
        => InitializeDatabase(GetDatabasePath());

    public static void InitializeDatabase(string databasePath)
    {
        using var db = CreateDbContext(databasePath);
        db.Database.Migrate();
    }
}
