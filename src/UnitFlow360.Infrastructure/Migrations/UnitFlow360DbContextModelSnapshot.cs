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
    }
}