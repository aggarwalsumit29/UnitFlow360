using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace UnitFlow360.Infrastructure.Data;

/// <summary>
/// Supplies a deterministic SQLite design-time context for EF migration tooling.
/// Runtime application databases are still created by DatabaseBootstrapper.
/// </summary>
public sealed class UnitFlow360DesignTimeFactory : IDesignTimeDbContextFactory<UnitFlow360DbContext>
{
    public UnitFlow360DbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<UnitFlow360DbContext>()
            .UseSqlite("Data Source=unitflow360-design-time.db")
            .Options;
        return new UnitFlow360DbContext(options);
    }
}
