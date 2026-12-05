using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using UnitFlow360.Infrastructure.Data;

#nullable disable

namespace UnitFlow360.Infrastructure.Migrations;

[DbContext(typeof(UnitFlow360DbContext))]
partial class UnitFlow360DbContextModelSnapshot : ModelSnapshot
{
    protected override void BuildModel(ModelBuilder modelBuilder)
    {
        modelBuilder.HasAnnotation("ProductVersion", "10.0.0");
        modelBuilder.HasAnnotation("Relational:MaxIdentifierLength", 64);

        modelBuilder.Entity("UnitFlow360.Core.Entities.ItemCategory", b =>
        {
            b.Property<int>("Id").ValueGeneratedOnAdd().HasColumnType("INTEGER");
            b.Property<DateTime>("CreatedAtUtc").HasColumnType("TEXT");
            b.Property<string>("Description").HasMaxLength(500).HasColumnType("TEXT");
            b.Property<bool>("IsActive").HasColumnType("INTEGER");
            b.Property<string>("Name").IsRequired().HasMaxLength(100).HasColumnType("TEXT");
            b.HasKey("Id");
            b.HasIndex("Name").IsUnique();
            b.ToTable("ItemCategories");
        });

        modelBuilder.Entity("UnitFlow360.Core.Entities.Item", b =>
        {
            b.Property<int>("Id").ValueGeneratedOnAdd().HasColumnType("INTEGER");
            b.Property<int>("CategoryId").HasColumnType("INTEGER");
            b.Property<string>("Code").IsRequired().HasMaxLength(50).HasColumnType("TEXT");
            b.Property<DateTime>("CreatedAtUtc").HasColumnType("TEXT");
            b.Property<string>("Description").HasMaxLength(1000).HasColumnType("TEXT");
            b.Property<bool>("IsActive").HasColumnType("INTEGER");
            b.Property<string>("Name").IsRequired().HasMaxLength(200).HasColumnType("TEXT");
            b.Property<string>("UnitOfMeasure").IsRequired().HasMaxLength(20).HasColumnType("TEXT");
            b.Property<DateTime?>("UpdatedAtUtc").HasColumnType("TEXT");
            b.HasKey("Id");
            b.HasIndex("CategoryId");
            b.HasIndex("Code").IsUnique();
            b.ToTable("Items");
        });

        modelBuilder.Entity("UnitFlow360.Core.Entities.Item", b =>
        {
            b.HasOne("UnitFlow360.Core.Entities.ItemCategory", "Category")
                .WithMany("Items")
                .HasForeignKey("CategoryId")
                .OnDelete(DeleteBehavior.Restrict)
                .IsRequired();
            b.Navigation("Category");
        });

        modelBuilder.Entity("UnitFlow360.Core.Entities.ItemCategory", b =>
        {
            b.Navigation("Items");
        });

        modelBuilder.Entity("UnitFlow360.Core.Entities.Party", b =>
        {
            b.Property<int>("Id").ValueGeneratedOnAdd().HasColumnType("INTEGER");
            b.Property<string>("BillingAddress").HasMaxLength(500).HasColumnType("TEXT");
            b.Property<string>("Code").IsRequired().HasMaxLength(30).HasColumnType("TEXT");
            b.Property<DateTime>("CreatedAtUtc").HasColumnType("TEXT");
            b.Property<decimal>("DefaultDiscountPercent").HasPrecision(5, 2).HasColumnType("TEXT");
            b.Property<string>("ContactPerson").HasMaxLength(100).HasColumnType("TEXT");
            b.Property<string>("Email").HasMaxLength(150).HasColumnType("TEXT");
            b.Property<bool>("IsActive").HasColumnType("INTEGER");
            b.Property<string>("GstNumber").HasMaxLength(20).HasColumnType("TEXT");
            b.Property<string>("Name").IsRequired().HasMaxLength(150).HasColumnType("TEXT");
            b.Property<string>("Phone").HasMaxLength(30).HasColumnType("TEXT");
            b.Property<string>("PriceListName").HasMaxLength(100).HasColumnType("TEXT");
            b.Property<string>("ShippingAddress").HasMaxLength(500).HasColumnType("TEXT");
            b.Property<string>("TransporterName").HasMaxLength(150).HasColumnType("TEXT");
            b.Property<DateTime?>("UpdatedAtUtc").HasColumnType("TEXT");
            b.HasKey("Id");
            b.HasIndex("Code").IsUnique();
            b.ToTable("Parties");
        });

        modelBuilder.Entity("UnitFlow360.Core.Entities.Supplier", b =>
        {
            b.Property<int>("Id").ValueGeneratedOnAdd().HasColumnType("INTEGER");
            b.Property<string>("Address").HasMaxLength(500).HasColumnType("TEXT");
            b.Property<string>("Code").IsRequired().HasMaxLength(30).HasColumnType("TEXT");
            b.Property<DateTime>("CreatedAtUtc").HasColumnType("TEXT");
            b.Property<string>("ContactPerson").HasMaxLength(100).HasColumnType("TEXT");
            b.Property<string>("Email").HasMaxLength(150).HasColumnType("TEXT");
            b.Property<int?>("ExpectedLeadTimeDays").HasColumnType("INTEGER");
            b.Property<string>("GstNumber").HasMaxLength(20).HasColumnType("TEXT");
            b.Property<bool>("IsActive").HasColumnType("INTEGER");
            b.Property<string>("Name").IsRequired().HasMaxLength(150).HasColumnType("TEXT");
            b.Property<string>("PaymentTerms").HasMaxLength(100).HasColumnType("TEXT");
            b.Property<string>("Phone").HasMaxLength(30).HasColumnType("TEXT");
            b.Property<DateTime?>("UpdatedAtUtc").HasColumnType("TEXT");
            b.HasKey("Id");
            b.HasIndex("Code").IsUnique();
            b.ToTable("Suppliers");
        });
    }
}