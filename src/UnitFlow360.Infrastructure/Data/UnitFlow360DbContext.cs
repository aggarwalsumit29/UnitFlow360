using Microsoft.EntityFrameworkCore;

namespace UnitFlow360.Infrastructure.Data;

public sealed class UnitFlow360DbContext(DbContextOptions<UnitFlow360DbContext> options)
    : DbContext(options)
{
}
