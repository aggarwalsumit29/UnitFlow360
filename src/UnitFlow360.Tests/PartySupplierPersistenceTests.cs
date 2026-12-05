using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using UnitFlow360.Core.Entities;
using UnitFlow360.Infrastructure.Data;
using Xunit;

namespace UnitFlow360.Tests;

public sealed class PartySupplierPersistenceTests
{
    private static async Task<(SqliteConnection Connection, DbContextOptions<UnitFlow360DbContext> Options)> CreateDatabase()
    {
        var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<UnitFlow360DbContext>().UseSqlite(connection).Options;
        await using var db = new UnitFlow360DbContext(options);
        await db.Database.MigrateAsync();
        return (connection, options);
    }

    [Fact]
    public async Task Party_can_store_discount_transporter_and_price_list()
    {
        var (connection, options) = await CreateDatabase();
        await using var keepAlive = connection;
        await using (var db = new UnitFlow360DbContext(options))
        {
            db.Parties.Add(new Party
            {
                Code = "CUST-001", Name = "Sample Customer", DefaultDiscountPercent = 7.5m,
                TransporterName = "ABC Transport", PriceListName = "Retail"
            });
            await db.SaveChangesAsync();
        }

        await using var verify = new UnitFlow360DbContext(options);
        var party = await verify.Parties.SingleAsync();
        Assert.Equal(7.5m, party.DefaultDiscountPercent);
        Assert.Equal("ABC Transport", party.TransporterName);
        Assert.Equal("Retail", party.PriceListName);
    }

    [Fact]
    public async Task Supplier_can_store_lead_time_and_payment_terms()
    {
        var (connection, options) = await CreateDatabase();
        await using var keepAlive = connection;
        await using (var db = new UnitFlow360DbContext(options))
        {
            db.Suppliers.Add(new Supplier
            {
                Code = "SUP-001", Name = "Sample Supplier",
                ExpectedLeadTimeDays = 5, PaymentTerms = "30 days"
            });
            await db.SaveChangesAsync();
        }

        await using var verify = new UnitFlow360DbContext(options);
        var supplier = await verify.Suppliers.SingleAsync();
        Assert.Equal(5, supplier.ExpectedLeadTimeDays);
        Assert.Equal("30 days", supplier.PaymentTerms);
    }
}
