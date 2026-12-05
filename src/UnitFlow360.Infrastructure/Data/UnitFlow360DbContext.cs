using Microsoft.EntityFrameworkCore;
using UnitFlow360.Core.Entities;

namespace UnitFlow360.Infrastructure.Data;

public sealed class UnitFlow360DbContext(DbContextOptions<UnitFlow360DbContext> options)
    : DbContext(options)
{
    public DbSet<ItemCategory> ItemCategories => Set<ItemCategory>();
    public DbSet<Item> Items => Set<Item>();
    public DbSet<Party> Parties => Set<Party>();
    public DbSet<Supplier> Suppliers => Set<Supplier>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<ItemCategory>(entity =>
        {
            entity.ToTable("ItemCategories");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Name).HasMaxLength(100).IsRequired();
            entity.Property(x => x.Description).HasMaxLength(500);
            entity.HasIndex(x => x.Name).IsUnique();
        });

        modelBuilder.Entity<Item>(entity =>
        {
            entity.ToTable("Items");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Code).HasMaxLength(50).IsRequired();
            entity.Property(x => x.Name).HasMaxLength(200).IsRequired();
            entity.Property(x => x.Description).HasMaxLength(1000);
            entity.Property(x => x.UnitOfMeasure).HasMaxLength(20).IsRequired();
            entity.HasIndex(x => x.Code).IsUnique();
            entity.HasOne(x => x.Category).WithMany(x => x.Items)
                .HasForeignKey(x => x.CategoryId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Party>(entity =>
        {
            entity.ToTable("Parties");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Code).HasMaxLength(30).IsRequired();
            entity.Property(x => x.Name).HasMaxLength(150).IsRequired();
            entity.Property(x => x.ContactPerson).HasMaxLength(100);
            entity.Property(x => x.Phone).HasMaxLength(30);
            entity.Property(x => x.Email).HasMaxLength(150);
            entity.Property(x => x.BillingAddress).HasMaxLength(500);
            entity.Property(x => x.ShippingAddress).HasMaxLength(500);
            entity.Property(x => x.GstNumber).HasMaxLength(20);
            entity.Property(x => x.DefaultDiscountPercent).HasPrecision(5, 2);
            entity.Property(x => x.TransporterName).HasMaxLength(150);
            entity.Property(x => x.PriceListName).HasMaxLength(100);
            entity.HasIndex(x => x.Code).IsUnique();
        });

        modelBuilder.Entity<Supplier>(entity =>
        {
            entity.ToTable("Suppliers");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Code).HasMaxLength(30).IsRequired();
            entity.Property(x => x.Name).HasMaxLength(150).IsRequired();
            entity.Property(x => x.ContactPerson).HasMaxLength(100);
            entity.Property(x => x.Phone).HasMaxLength(30);
            entity.Property(x => x.Email).HasMaxLength(150);
            entity.Property(x => x.Address).HasMaxLength(500);
            entity.Property(x => x.GstNumber).HasMaxLength(20);
            entity.Property(x => x.PaymentTerms).HasMaxLength(100);
            entity.HasIndex(x => x.Code).IsUnique();
        });
    }
}
