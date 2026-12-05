using Microsoft.EntityFrameworkCore;
using UnitFlow360.Core.Entities;
using UnitFlow360.Infrastructure.Data;

namespace UnitFlow360.Infrastructure.Services;

public sealed class PartySupplierMasterService
{
    public IReadOnlyList<Party> GetParties(string? search = null, bool includeInactive = false)
    {
        using var db = DatabaseBootstrapper.CreateDbContext();
        var query = db.Parties.AsNoTracking().AsQueryable();
        if (!includeInactive) query = query.Where(x => x.IsActive);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLowerInvariant();
            query = query.Where(x => x.Code.ToLower().Contains(term) || x.Name.ToLower().Contains(term)
                || (x.Phone != null && x.Phone.Contains(term)));
        }
        return query.OrderBy(x => x.Name).ToList();
    }

    public IReadOnlyList<Supplier> GetSuppliers(string? search = null, bool includeInactive = false)
    {
        using var db = DatabaseBootstrapper.CreateDbContext();
        var query = db.Suppliers.AsNoTracking().AsQueryable();
        if (!includeInactive) query = query.Where(x => x.IsActive);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLowerInvariant();
            query = query.Where(x => x.Code.ToLower().Contains(term) || x.Name.ToLower().Contains(term)
                || (x.Phone != null && x.Phone.Contains(term)));
        }
        return query.OrderBy(x => x.Name).ToList();
    }

    public void SaveParty(Party party)
    {
        ArgumentNullException.ThrowIfNull(party);
        party.Code = NormalizeCode(party.Code, "Party");
        party.Name = Required(party.Name, "party name");
        party.ContactPerson = Clean(party.ContactPerson);
        party.Phone = Clean(party.Phone);
        party.Email = Clean(party.Email);
        party.BillingAddress = Clean(party.BillingAddress);
        party.ShippingAddress = Clean(party.ShippingAddress);
        party.GstNumber = Clean(party.GstNumber)?.ToUpperInvariant();
        party.TransporterName = Clean(party.TransporterName);
        party.PriceListName = Clean(party.PriceListName);
        if (party.Name.Length > 150) throw new InvalidOperationException("Party name cannot exceed 150 characters.");
        if (party.DefaultDiscountPercent is < 0 or > 100)
            throw new InvalidOperationException("Discount must be between 0 and 100 percent.");

        using var db = DatabaseBootstrapper.CreateDbContext();
        if (db.Parties.Any(x => x.Code == party.Code && x.Id != party.Id))
            throw new InvalidOperationException("This party code already exists.");

        if (party.Id == 0)
        {
            party.CreatedAtUtc = DateTime.UtcNow;
            db.Parties.Add(party);
        }
        else
        {
            var existing = db.Parties.SingleOrDefault(x => x.Id == party.Id)
                ?? throw new InvalidOperationException("Party not found.");
            existing.Code = party.Code; existing.Name = party.Name;
            existing.ContactPerson = party.ContactPerson; existing.Phone = party.Phone;
            existing.Email = party.Email; existing.BillingAddress = party.BillingAddress;
            existing.ShippingAddress = party.ShippingAddress; existing.GstNumber = party.GstNumber;
            existing.DefaultDiscountPercent = party.DefaultDiscountPercent;
            existing.TransporterName = party.TransporterName; existing.PriceListName = party.PriceListName;
            existing.IsActive = party.IsActive; existing.UpdatedAtUtc = DateTime.UtcNow;
        }
        db.SaveChanges();
    }

    public void SaveSupplier(Supplier supplier)
    {
        ArgumentNullException.ThrowIfNull(supplier);
        supplier.Code = NormalizeCode(supplier.Code, "Supplier");
        supplier.Name = Required(supplier.Name, "supplier name");
        supplier.ContactPerson = Clean(supplier.ContactPerson);
        supplier.Phone = Clean(supplier.Phone);
        supplier.Email = Clean(supplier.Email);
        supplier.Address = Clean(supplier.Address);
        supplier.GstNumber = Clean(supplier.GstNumber)?.ToUpperInvariant();
        supplier.PaymentTerms = Clean(supplier.PaymentTerms);
        if (supplier.Name.Length > 150) throw new InvalidOperationException("Supplier name cannot exceed 150 characters.");
        if (supplier.ExpectedLeadTimeDays is < 0)
            throw new InvalidOperationException("Expected lead time cannot be negative.");

        using var db = DatabaseBootstrapper.CreateDbContext();
        if (db.Suppliers.Any(x => x.Code == supplier.Code && x.Id != supplier.Id))
            throw new InvalidOperationException("This supplier code already exists.");

        if (supplier.Id == 0)
        {
            supplier.CreatedAtUtc = DateTime.UtcNow;
            db.Suppliers.Add(supplier);
        }
        else
        {
            var existing = db.Suppliers.SingleOrDefault(x => x.Id == supplier.Id)
                ?? throw new InvalidOperationException("Supplier not found.");
            existing.Code = supplier.Code; existing.Name = supplier.Name;
            existing.ContactPerson = supplier.ContactPerson; existing.Phone = supplier.Phone;
            existing.Email = supplier.Email; existing.Address = supplier.Address;
            existing.GstNumber = supplier.GstNumber; existing.PaymentTerms = supplier.PaymentTerms;
            existing.ExpectedLeadTimeDays = supplier.ExpectedLeadTimeDays;
            existing.IsActive = supplier.IsActive; existing.UpdatedAtUtc = DateTime.UtcNow;
        }
        db.SaveChanges();
    }

    private static string NormalizeCode(string value, string type)
    {
        var code = Required(value, type + " code").ToUpperInvariant();
        if (code.Length > 30) throw new InvalidOperationException(type + " code cannot exceed 30 characters.");
        return code;
    }

    private static string Required(string? value, string field) =>
        string.IsNullOrWhiteSpace(value) ? throw new InvalidOperationException("Enter " + field + ".") : value.Trim();

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
