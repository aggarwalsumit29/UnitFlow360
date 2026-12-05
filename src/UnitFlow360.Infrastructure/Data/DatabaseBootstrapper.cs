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
    {
        var databasePath = GetDatabasePath();
        var options = new DbContextOptionsBuilder<UnitFlow360DbContext>()
            .UseSqlite($"Data Source={databasePath};Foreign Keys=True")
            .Options;

        return new UnitFlow360DbContext(options);
    }

    public static void InitializeDatabase()
    {
        using var db = CreateDbContext();
        db.Database.EnsureCreated();
    }
}
