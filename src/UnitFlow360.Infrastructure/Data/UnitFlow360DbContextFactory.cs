using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace UnitFlow360.Infrastructure.Data;

public sealed class UnitFlow360DbContextFactory : IDesignTimeDbContextFactory<UnitFlow360DbContext>
{
    public UnitFlow360DbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<UnitFlow360DbContext>()
            .UseSqlite("Data Source=unitflow360-design-time.db;Foreign Keys=True")
            .Options;

        return new UnitFlow360DbContext(options);
    }
}