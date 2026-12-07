using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using UnitFlow360.Core.Entities;
using UnitFlow360.Infrastructure.Data;
using Xunit;

namespace UnitFlow360.Tests;

public sealed class PriceListPersistenceTests
{
    [Fact]
    public async Task Price_list_entries_persist_and_are_unique_per_list_and_item()
    {
        var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await using var keepAlive = connection;
        var options = new DbContextOptionsBuilder<UnitFlow360DbContext>().UseSqlite(connection).Options;

        int itemId;
        await using (var db = new UnitFlow360DbContext(options))
        {
            await db.Database.MigrateAsync();
            var category = new ItemCategory { Name = "Finished Goods" };
            db.ItemCategories.Add(category);
            await db.SaveChangesAsync();
            var item = new Item { Code = "PL-ITEM-01", Name = "Price List Test Item", CategoryId = category.Id, UnitOfMeasure = "Nos" };
            db.Items.Add(item);
            await db.SaveChangesAsync();
            itemId = item.Id;

            db.PriceListEntries.Add(new PriceListEntry { PriceListName = "Retail", ItemId = itemId, UnitPrice = 125.50m });
            db.PriceListEntries.Add(new PriceListEntry { PriceListName = "Wholesale", ItemId = itemId, UnitPrice = 110m });
            await db.SaveChangesAsync();
        }

        await using (var verify = new UnitFlow360DbContext(options))
        {
            var retail = await verify.PriceListEntries.SingleAsync(x => x.PriceListName == "Retail");
            Assert.Equal(125.50m, retail.UnitPrice);
            Assert.Equal(2, await verify.PriceListEntries.CountAsync());
            verify.PriceListEntries.Add(new PriceListEntry { PriceListName = "retail", ItemId = itemId, UnitPrice = 120m });
            await Assert.ThrowsAsync<DbUpdateException>(() => verify.SaveChangesAsync());
        }
    }
}