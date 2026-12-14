using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace UnitFlow360.Infrastructure.Data;

/// <summary>
/// Provides a deterministic SQLite context for EF Core migration tooling.
/// The design-time database is never the user's application database.
/// </summary>
public sealed class UnitFlow360DesignTimeDbContextFactory
    : IDesignTimeDbContextFactory<UnitFlow360DbContext>
{
    public UnitFlow360DbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<UnitFlow360DbContext>()
            .UseSqlite("Data Source=unitflow360-design-time.db;Foreign Keys=True")
            .Options;

        return new UnitFlow360DbContext(options);
    }
}
