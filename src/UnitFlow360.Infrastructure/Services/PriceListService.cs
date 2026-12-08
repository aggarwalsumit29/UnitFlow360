using Microsoft.EntityFrameworkCore;
using UnitFlow360.Core.Entities;
using UnitFlow360.Infrastructure.Data;

namespace UnitFlow360.Infrastructure.Services;

public sealed record PriceListItemOption(int Id, string Code, string Name, string Unit);
public sealed record PriceListEntryRow(int Id, int ItemId, string ItemCode, string ItemName, string Unit, decimal UnitPrice);

public sealed class PriceListService
{
    public IReadOnlyList<string> GetPriceListNames()
    {
        using var db = DatabaseBootstrapper.CreateDbContext();
        return db.PriceListEntries.AsNoTracking().Select(x => x.PriceListName)
            .Distinct().OrderBy(x => x).ToList();
    }

    public IReadOnlyList<PriceListItemOption> GetActiveItems()
    {
        using var db = DatabaseBootstrapper.CreateDbContext();
        return db.Items.AsNoTracking().Where(x => x.IsActive).OrderBy(x => x.Code)
            .Select(x => new PriceListItemOption(x.Id, x.Code, x.Name, x.UnitOfMeasure)).ToList();
    }

    public IReadOnlyList<PriceListEntryRow> GetEntries(string? priceListName)
    {
        var name = CleanName(priceListName);
        if (name is null) return Array.Empty<PriceListEntryRow>();
        using var db = DatabaseBootstrapper.CreateDbContext();

        // Keep filtering, joining and sorting on scalar entity properties so EF Core
        // can translate the query to SQLite before constructing the row record.
        return db.PriceListEntries.AsNoTracking()
            .Where(entry => entry.PriceListName == name)
            .Join(db.Items.AsNoTracking(), entry => entry.ItemId, item => item.Id,
                (entry, item) => new
                {
                    EntryId = entry.Id,
                    ItemId = item.Id,
                    ItemCode = item.Code,
                    ItemName = item.Name,
                    Unit = item.UnitOfMeasure,
                    UnitPrice = entry.UnitPrice
                })
            .OrderBy(row => row.ItemCode)
            .Select(row => new PriceListEntryRow(
                row.EntryId, row.ItemId, row.ItemCode, row.ItemName, row.Unit, row.UnitPrice))
            .ToList();
    }

    public void SaveEntry(string? priceListName, int itemId, decimal unitPrice)
    {
        var name = CleanName(priceListName)
            ?? throw new InvalidOperationException("Enter a price list name.");
        if (unitPrice < 0 || decimal.Round(unitPrice, 2) != unitPrice)
            throw new InvalidOperationException("Unit price must be zero or greater and have no more than 2 decimal places.");

        using var db = DatabaseBootstrapper.CreateDbContext();
        if (!db.Items.Any(x => x.Id == itemId && x.IsActive))
            throw new InvalidOperationException("Select an active item.");
        var entry = db.PriceListEntries.SingleOrDefault(x => x.PriceListName == name && x.ItemId == itemId);
        if (entry is null)
            db.PriceListEntries.Add(new PriceListEntry { PriceListName = name, ItemId = itemId, UnitPrice = unitPrice });
        else
        {
            entry.UnitPrice = unitPrice;
            entry.UpdatedAtUtc = DateTime.UtcNow;
        }
        db.SaveChanges();
    }

    public void DeleteEntry(int entryId)
    {
        using var db = DatabaseBootstrapper.CreateDbContext();
        var entry = db.PriceListEntries.SingleOrDefault(x => x.Id == entryId)
            ?? throw new InvalidOperationException("Price list entry not found.");
        db.PriceListEntries.Remove(entry);
        db.SaveChanges();
    }

    public decimal? GetPrice(string? priceListName, int itemId)
    {
        var name = CleanName(priceListName);
        if (name is null) return null;
        using var db = DatabaseBootstrapper.CreateDbContext();
        return db.PriceListEntries.AsNoTracking()
            .Where(x => x.PriceListName == name && x.ItemId == itemId)
            .Select(x => (decimal?)x.UnitPrice).SingleOrDefault();
    }

    private static string? CleanName(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        var name = value.Trim();
        if (name.Length > 100) throw new InvalidOperationException("Price list name cannot exceed 100 characters.");
        return name;
    }
}