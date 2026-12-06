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
            b.HasKey("Id"); b.HasIndex("Name").IsUnique(); b.ToTable("ItemCategories");
        });
        modelBuilder.Entity("UnitFlow360.Core.Entities.Item", b =>
        {
            b.Property<int>("Id").ValueGeneratedOnAdd().HasColumnType("INTEGER");
            b.Property<int>("CategoryId").HasColumnType("INTEGER");
            b.Property<int?>("PreferredSupplierId").HasColumnType("INTEGER");
            b.Property<string>("Code").IsRequired().HasMaxLength(50).HasColumnType("TEXT");
            b.Property<DateTime>("CreatedAtUtc").HasColumnType("TEXT");
            b.Property<string>("Description").HasMaxLength(1000).HasColumnType("TEXT");
            b.Property<bool>("IsActive").HasColumnType("INTEGER");
            b.Property<string>("Name").IsRequired().HasMaxLength(200).HasColumnType("TEXT");
            b.Property<decimal>("ReorderLevel").HasPrecision(18, 3).HasColumnType("TEXT");
            b.Property<decimal>("TargetStockLevel").HasPrecision(18, 3).HasColumnType("TEXT");
            b.Property<string>("UnitOfMeasure").IsRequired().HasMaxLength(20).HasColumnType("TEXT");
            b.Property<DateTime?>("UpdatedAtUtc").HasColumnType("TEXT");
            b.HasKey("Id"); b.HasIndex("CategoryId"); b.HasIndex("Code").IsUnique(); b.HasIndex("PreferredSupplierId"); b.ToTable("Items");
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
            b.HasKey("Id"); b.HasIndex("Code").IsUnique(); b.ToTable("Parties");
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
            b.HasKey("Id"); b.HasIndex("Code").IsUnique(); b.ToTable("Suppliers");
        });
        modelBuilder.Entity("UnitFlow360.Core.Entities.SalesOrder", b =>
        {
            b.Property<int>("Id").ValueGeneratedOnAdd().HasColumnType("INTEGER");
            b.Property<string>("OrderNumber").IsRequired().HasMaxLength(30).HasColumnType("TEXT");
            b.Property<int>("PartyId").HasColumnType("INTEGER");
            b.Property<string>("PartyCodeSnapshot").IsRequired().HasMaxLength(30).HasColumnType("TEXT");
            b.Property<string>("PartyNameSnapshot").IsRequired().HasMaxLength(150).HasColumnType("TEXT");
            b.Property<DateTime>("OrderDate").HasColumnType("TEXT");
            b.Property<DateTime?>("RequiredByDate").HasColumnType("TEXT");
            b.Property<string>("Status").IsRequired().HasMaxLength(30).HasColumnType("TEXT");
            b.Property<string>("Notes").HasMaxLength(1000).HasColumnType("TEXT");
            b.Property<DateTime>("CreatedAtUtc").HasColumnType("TEXT");
            b.Property<DateTime?>("UpdatedAtUtc").HasColumnType("TEXT");
            b.Property<DateTime?>("ConfirmedAtUtc").HasColumnType("TEXT");
            b.HasKey("Id"); b.HasIndex("OrderNumber").IsUnique(); b.HasIndex("PartyId", "OrderDate"); b.ToTable("SalesOrders");
        });
        modelBuilder.Entity("UnitFlow360.Core.Entities.SalesOrderLine", b =>
        {
            b.Property<int>("Id").ValueGeneratedOnAdd().HasColumnType("INTEGER");
            b.Property<int>("SalesOrderId").HasColumnType("INTEGER");
            b.Property<int>("ItemId").HasColumnType("INTEGER");
            b.Property<string>("ItemCodeSnapshot").IsRequired().HasMaxLength(50).HasColumnType("TEXT");
            b.Property<string>("ItemNameSnapshot").IsRequired().HasMaxLength(200).HasColumnType("TEXT");
            b.Property<string>("UnitOfMeasureSnapshot").IsRequired().HasMaxLength(20).HasColumnType("TEXT");
            b.Property<decimal>("Quantity").HasPrecision(18, 3).HasColumnType("TEXT");
            b.Property<decimal>("UnitPrice").HasPrecision(18, 2).HasColumnType("TEXT");
            b.Property<decimal>("DiscountPercent").HasPrecision(5, 2).HasColumnType("TEXT");
            b.HasKey("Id"); b.HasIndex("SalesOrderId"); b.HasIndex("ItemId"); b.ToTable("SalesOrderLines");
        });

        modelBuilder.Entity("UnitFlow360.Core.Entities.DispatchDocument", b =>
        {
            b.Property<int>("Id").ValueGeneratedOnAdd().HasColumnType("INTEGER");
            b.Property<string>("DispatchNumber").IsRequired().HasMaxLength(30).HasColumnType("TEXT");
            b.Property<DateTime>("DispatchDate").HasColumnType("TEXT");
            b.Property<int>("PartyId").HasColumnType("INTEGER");
            b.Property<string>("PartyCodeSnapshot").IsRequired().HasMaxLength(30).HasColumnType("TEXT");
            b.Property<string>("PartyNameSnapshot").IsRequired().HasMaxLength(150).HasColumnType("TEXT");
            b.Property<string>("TransporterName").HasMaxLength(150).HasColumnType("TEXT");
            b.Property<string>("VehicleNumber").HasMaxLength(30).HasColumnType("TEXT");
            b.Property<string>("LrNumber").HasMaxLength(50).HasColumnType("TEXT");
            b.Property<string>("Notes").HasMaxLength(1000).HasColumnType("TEXT");
            b.Property<string>("Status").IsRequired().HasMaxLength(20).HasColumnType("TEXT");
            b.Property<DateTime>("CreatedAtUtc").HasColumnType("TEXT");
            b.HasKey("Id"); b.HasIndex("DispatchNumber").IsUnique(); b.HasIndex("PartyId", "DispatchDate"); b.ToTable("DispatchDocuments");
        });
        modelBuilder.Entity("UnitFlow360.Core.Entities.DispatchLine", b =>
        {
            b.Property<int>("Id").ValueGeneratedOnAdd().HasColumnType("INTEGER");
            b.Property<int>("DispatchDocumentId").HasColumnType("INTEGER");
            b.Property<int>("SalesOrderLineId").HasColumnType("INTEGER");
            b.Property<int>("ItemId").HasColumnType("INTEGER");
            b.Property<string>("ItemCodeSnapshot").IsRequired().HasMaxLength(50).HasColumnType("TEXT");
            b.Property<string>("ItemNameSnapshot").IsRequired().HasMaxLength(200).HasColumnType("TEXT");
            b.Property<string>("UnitOfMeasureSnapshot").IsRequired().HasMaxLength(20).HasColumnType("TEXT");
            b.Property<decimal>("Quantity").HasPrecision(18, 3).HasColumnType("TEXT");
            b.HasKey("Id"); b.HasIndex("DispatchDocumentId"); b.HasIndex("SalesOrderLineId"); b.HasIndex("ItemId"); b.ToTable("DispatchLines");
        });

        modelBuilder.Entity("UnitFlow360.Core.Entities.StockMovement", b =>
        {
            b.Property<int>("Id").ValueGeneratedOnAdd().HasColumnType("INTEGER");
            b.Property<string>("DocumentNumber").IsRequired().HasMaxLength(30).HasColumnType("TEXT");
            b.Property<string>("MovementType").IsRequired().HasMaxLength(20).HasColumnType("TEXT");
            b.Property<DateTime>("MovementDate").HasColumnType("TEXT");
            b.Property<string>("Reference").HasMaxLength(100).HasColumnType("TEXT");
            b.Property<string>("Notes").HasMaxLength(1000).HasColumnType("TEXT");
            b.Property<DateTime>("CreatedAtUtc").HasColumnType("TEXT");
            b.HasKey("Id"); b.HasIndex("DocumentNumber").IsUnique();
            b.HasIndex("MovementDate"); b.ToTable("StockMovements");
        });

        modelBuilder.Entity("UnitFlow360.Core.Entities.PurchaseRequest", b =>
        {
            b.Property<int>("Id").ValueGeneratedOnAdd().HasColumnType("INTEGER");
            b.Property<DateTime>("CreatedAtUtc").HasColumnType("TEXT");
            b.Property<DateTime>("RequestDate").HasColumnType("TEXT");
            b.Property<string>("RequestNumber").IsRequired().HasMaxLength(30).HasColumnType("TEXT");
            b.Property<string>("Status").IsRequired().HasMaxLength(20).HasColumnType("TEXT");
            b.Property<string>("Notes").HasMaxLength(1000).HasColumnType("TEXT");
            b.HasKey("Id"); b.HasIndex("RequestNumber").IsUnique(); b.ToTable("PurchaseRequests");
        });
        modelBuilder.Entity("UnitFlow360.Core.Entities.PurchaseRequestLine", b =>
        {
            b.Property<int>("Id").ValueGeneratedOnAdd().HasColumnType("INTEGER");
            b.Property<int>("PurchaseRequestId").HasColumnType("INTEGER"); b.Property<int>("ItemId").HasColumnType("INTEGER");
            b.Property<string>("ItemCodeSnapshot").IsRequired().HasMaxLength(50).HasColumnType("TEXT");
            b.Property<string>("ItemNameSnapshot").IsRequired().HasMaxLength(200).HasColumnType("TEXT");
            b.Property<string>("UnitSnapshot").IsRequired().HasMaxLength(20).HasColumnType("TEXT");
            b.Property<decimal>("Quantity").HasPrecision(18,3).HasColumnType("TEXT");
            b.Property<decimal>("OrderedQuantity").HasPrecision(18,3).HasColumnType("TEXT");
            b.HasKey("Id"); b.HasIndex("PurchaseRequestId"); b.HasIndex("ItemId"); b.ToTable("PurchaseRequestLines");
        });
        modelBuilder.Entity("UnitFlow360.Core.Entities.SupplierQuotation", b =>
        {
            b.Property<int>("Id").ValueGeneratedOnAdd().HasColumnType("INTEGER");
            b.Property<string>("QuotationNumber").IsRequired().HasMaxLength(30).HasColumnType("TEXT");
            b.Property<int>("PurchaseRequestId").HasColumnType("INTEGER"); b.Property<int>("SupplierId").HasColumnType("INTEGER");
            b.Property<string>("SupplierNameSnapshot").IsRequired().HasMaxLength(150).HasColumnType("TEXT");
            b.Property<DateTime>("QuotationDate").HasColumnType("TEXT"); b.Property<DateTime?>("ValidUntil").HasColumnType("TEXT");
            b.Property<string>("Status").IsRequired().HasMaxLength(20).HasColumnType("TEXT");
            b.Property<string>("Notes").HasMaxLength(1000).HasColumnType("TEXT");
            b.HasKey("Id"); b.HasIndex("PurchaseRequestId"); b.HasIndex("QuotationNumber").IsUnique(); b.HasIndex("SupplierId"); b.ToTable("SupplierQuotations");
        });
        modelBuilder.Entity("UnitFlow360.Core.Entities.SupplierQuotationLine", b =>
        {
            b.Property<int>("Id").ValueGeneratedOnAdd().HasColumnType("INTEGER");
            b.Property<int>("SupplierQuotationId").HasColumnType("INTEGER"); b.Property<int>("ItemId").HasColumnType("INTEGER");
            b.Property<decimal>("Quantity").HasPrecision(18,3).HasColumnType("TEXT");
            b.Property<decimal>("UnitPrice").HasPrecision(18,2).HasColumnType("TEXT");
            b.Property<decimal>("TaxPercent").HasPrecision(5,2).HasColumnType("TEXT");
            b.Property<decimal>("FreightPerUnit").HasPrecision(18,2).HasColumnType("TEXT");
            b.HasKey("Id"); b.HasIndex("SupplierQuotationId"); b.HasIndex("ItemId"); b.ToTable("SupplierQuotationLines");
        });
        modelBuilder.Entity("UnitFlow360.Core.Entities.PurchaseOrder", b =>
        {
            b.Property<int>("Id").ValueGeneratedOnAdd().HasColumnType("INTEGER");
            b.Property<string>("PurchaseOrderNumber").IsRequired().HasMaxLength(30).HasColumnType("TEXT");
            b.Property<int>("SupplierId").HasColumnType("INTEGER");
            b.Property<string>("SupplierCodeSnapshot").IsRequired().HasMaxLength(30).HasColumnType("TEXT");
            b.Property<string>("SupplierNameSnapshot").IsRequired().HasMaxLength(150).HasColumnType("TEXT");
            b.Property<DateTime>("OrderDate").HasColumnType("TEXT"); b.Property<DateTime?>("ExpectedDate").HasColumnType("TEXT");
            b.Property<string>("Status").IsRequired().HasMaxLength(20).HasColumnType("TEXT");
            b.Property<string>("SupplierInvoiceReference").HasMaxLength(100).HasColumnType("TEXT");
            b.Property<string>("Notes").HasMaxLength(1000).HasColumnType("TEXT"); b.Property<DateTime>("CreatedAtUtc").HasColumnType("TEXT");
            b.HasKey("Id"); b.HasIndex("PurchaseOrderNumber").IsUnique(); b.HasIndex("SupplierId"); b.ToTable("PurchaseOrders");
        });
        modelBuilder.Entity("UnitFlow360.Core.Entities.PurchaseOrderLine", b =>
        {
            b.Property<int>("Id").ValueGeneratedOnAdd().HasColumnType("INTEGER");
            b.Property<int>("PurchaseOrderId").HasColumnType("INTEGER"); b.Property<int>("ItemId").HasColumnType("INTEGER");
            b.Property<string>("ItemCodeSnapshot").IsRequired().HasMaxLength(50).HasColumnType("TEXT");
            b.Property<string>("ItemNameSnapshot").IsRequired().HasMaxLength(200).HasColumnType("TEXT");
            b.Property<string>("UnitSnapshot").IsRequired().HasMaxLength(20).HasColumnType("TEXT");
            b.Property<decimal>("OrderedQuantity").HasPrecision(18,3).HasColumnType("TEXT");
            b.Property<decimal>("ReceivedQuantity").HasPrecision(18,3).HasColumnType("TEXT");
            b.Property<decimal>("RejectedQuantity").HasPrecision(18,3).HasColumnType("TEXT");
            b.Property<decimal>("UnitPrice").HasPrecision(18,2).HasColumnType("TEXT");
            b.HasKey("Id"); b.HasIndex("PurchaseOrderId"); b.HasIndex("ItemId"); b.ToTable("PurchaseOrderLines");
        });
        modelBuilder.Entity("UnitFlow360.Core.Entities.GoodsReceipt", b =>
        {
            b.Property<int>("Id").ValueGeneratedOnAdd().HasColumnType("INTEGER");
            b.Property<string>("ReceiptNumber").IsRequired().HasMaxLength(30).HasColumnType("TEXT");
            b.Property<int>("PurchaseOrderId").HasColumnType("INTEGER"); b.Property<DateTime>("ReceiptDate").HasColumnType("TEXT");
            b.Property<string>("SupplierInvoiceNumber").HasMaxLength(100).HasColumnType("TEXT");
            b.Property<DateTime?>("SupplierInvoiceDate").HasColumnType("TEXT");
            b.Property<string>("Status").IsRequired().HasMaxLength(20).HasColumnType("TEXT");
            b.Property<string>("Notes").HasMaxLength(1000).HasColumnType("TEXT"); b.Property<DateTime>("CreatedAtUtc").HasColumnType("TEXT");
            b.HasKey("Id"); b.HasIndex("PurchaseOrderId"); b.HasIndex("ReceiptNumber").IsUnique(); b.ToTable("GoodsReceipts");
        });
        modelBuilder.Entity("UnitFlow360.Core.Entities.GoodsReceiptLine", b =>
        {
            b.Property<int>("Id").ValueGeneratedOnAdd().HasColumnType("INTEGER");
            b.Property<int>("GoodsReceiptId").HasColumnType("INTEGER"); b.Property<int>("PurchaseOrderLineId").HasColumnType("INTEGER"); b.Property<int>("ItemId").HasColumnType("INTEGER");
            b.Property<decimal>("ReceivedQuantity").HasPrecision(18,3).HasColumnType("TEXT"); b.Property<decimal>("RejectedQuantity").HasPrecision(18,3).HasColumnType("TEXT");
            b.Property<string>("Condition").IsRequired().HasMaxLength(30).HasColumnType("TEXT"); b.Property<string>("InspectionNotes").HasMaxLength(500).HasColumnType("TEXT");
            b.HasKey("Id"); b.HasIndex("GoodsReceiptId"); b.HasIndex("PurchaseOrderLineId"); b.HasIndex("ItemId"); b.ToTable("GoodsReceiptLines");
        });
        modelBuilder.Entity("UnitFlow360.Core.Entities.PackingDocument", b =>
        {
            b.Property<int>("Id").ValueGeneratedOnAdd().HasColumnType("INTEGER");
            b.Property<string>("PackingNumber").IsRequired().HasMaxLength(30).HasColumnType("TEXT"); b.Property<int>("SalesOrderId").HasColumnType("INTEGER");
            b.Property<DateTime>("PackingDate").HasColumnType("TEXT"); b.Property<int>("PackageCount").HasColumnType("INTEGER");
            b.Property<string>("PackageDescription").HasMaxLength(500).HasColumnType("TEXT"); b.Property<string>("Status").IsRequired().HasMaxLength(20).HasColumnType("TEXT");
            b.Property<string>("Notes").HasMaxLength(1000).HasColumnType("TEXT");
            b.HasKey("Id"); b.HasIndex("PackingNumber").IsUnique(); b.HasIndex("SalesOrderId"); b.ToTable("PackingDocuments");
        });
        modelBuilder.Entity("UnitFlow360.Core.Entities.PackingLine", b =>
        {
            b.Property<int>("Id").ValueGeneratedOnAdd().HasColumnType("INTEGER");
            b.Property<int>("PackingDocumentId").HasColumnType("INTEGER"); b.Property<int>("SalesOrderLineId").HasColumnType("INTEGER"); b.Property<int>("ItemId").HasColumnType("INTEGER");
            b.Property<decimal>("Quantity").HasPrecision(18,3).HasColumnType("TEXT");
            b.HasKey("Id"); b.HasIndex("PackingDocumentId"); b.HasIndex("SalesOrderLineId"); b.HasIndex("ItemId"); b.ToTable("PackingLines");
        });
        modelBuilder.Entity("UnitFlow360.Core.Entities.CustomerReturn", b =>
        {
            b.Property<int>("Id").ValueGeneratedOnAdd().HasColumnType("INTEGER");
            b.Property<string>("ReturnNumber").IsRequired().HasMaxLength(30).HasColumnType("TEXT"); b.Property<int>("DispatchDocumentId").HasColumnType("INTEGER");
            b.Property<DateTime>("ReturnDate").HasColumnType("TEXT"); b.Property<string>("Reason").IsRequired().HasMaxLength(300).HasColumnType("TEXT");
            b.Property<string>("Status").IsRequired().HasMaxLength(20).HasColumnType("TEXT"); b.Property<string>("Notes").HasMaxLength(1000).HasColumnType("TEXT");
            b.Property<DateTime>("CreatedAtUtc").HasColumnType("TEXT");
            b.HasKey("Id"); b.HasIndex("DispatchDocumentId"); b.HasIndex("ReturnNumber").IsUnique(); b.ToTable("CustomerReturns");
        });
        modelBuilder.Entity("UnitFlow360.Core.Entities.CustomerReturnLine", b =>
        {
            b.Property<int>("Id").ValueGeneratedOnAdd().HasColumnType("INTEGER");
            b.Property<int>("CustomerReturnId").HasColumnType("INTEGER"); b.Property<int>("DispatchLineId").HasColumnType("INTEGER"); b.Property<int>("ItemId").HasColumnType("INTEGER");
            b.Property<decimal>("Quantity").HasPrecision(18,3).HasColumnType("TEXT");
            b.Property<string>("Disposition").IsRequired().HasMaxLength(20).HasColumnType("TEXT"); b.Property<string>("InspectionNotes").HasMaxLength(500).HasColumnType("TEXT");
            b.HasKey("Id"); b.HasIndex("CustomerReturnId"); b.HasIndex("DispatchLineId"); b.HasIndex("ItemId"); b.ToTable("CustomerReturnLines");
        });
        modelBuilder.Entity("UnitFlow360.Core.Entities.AuditEntry", b =>
        {
            b.Property<long>("Id").ValueGeneratedOnAdd().HasColumnType("INTEGER");
            b.Property<DateTime>("OccurredAtUtc").HasColumnType("TEXT"); b.Property<string>("Action").IsRequired().HasMaxLength(50).HasColumnType("TEXT");
            b.Property<string>("EntityType").IsRequired().HasMaxLength(80).HasColumnType("TEXT"); b.Property<string>("EntityKey").IsRequired().HasMaxLength(80).HasColumnType("TEXT");
            b.Property<string>("Details").HasMaxLength(2000).HasColumnType("TEXT"); b.Property<string>("UserName").IsRequired().HasMaxLength(100).HasColumnType("TEXT");
            b.HasKey("Id"); b.HasIndex("OccurredAtUtc"); b.ToTable("AuditEntries");
        });

        modelBuilder.Entity("UnitFlow360.Core.Entities.DispatchDocument", b =>
        {
            b.HasOne("UnitFlow360.Core.Entities.Party", null).WithMany()
                .HasForeignKey("PartyId").OnDelete(DeleteBehavior.Restrict).IsRequired();
        });
        modelBuilder.Entity("UnitFlow360.Core.Entities.DispatchLine", b =>
        {
            b.HasOne("UnitFlow360.Core.Entities.DispatchDocument", "DispatchDocument").WithMany("Lines")
                .HasForeignKey("DispatchDocumentId").OnDelete(DeleteBehavior.Cascade).IsRequired();
            b.HasOne("UnitFlow360.Core.Entities.SalesOrderLine", "SalesOrderLine").WithMany()
                .HasForeignKey("SalesOrderLineId").OnDelete(DeleteBehavior.Restrict).IsRequired();
            b.HasOne("UnitFlow360.Core.Entities.Item", null).WithMany()
                .HasForeignKey("ItemId").OnDelete(DeleteBehavior.Restrict).IsRequired();
            b.Navigation("DispatchDocument"); b.Navigation("SalesOrderLine");
        });
        modelBuilder.Entity("UnitFlow360.Core.Entities.StockMovementLine", b =>
        {
            b.Property<int>("Id").ValueGeneratedOnAdd().HasColumnType("INTEGER");
            b.Property<int>("StockMovementId").HasColumnType("INTEGER");
            b.Property<int>("ItemId").HasColumnType("INTEGER");
            b.Property<string>("ItemCodeSnapshot").IsRequired().HasMaxLength(50).HasColumnType("TEXT");
            b.Property<string>("ItemNameSnapshot").IsRequired().HasMaxLength(200).HasColumnType("TEXT");
            b.Property<string>("UnitOfMeasureSnapshot").IsRequired().HasMaxLength(20).HasColumnType("TEXT");
            b.Property<decimal>("Quantity").HasPrecision(18, 3).HasColumnType("TEXT");
            b.HasKey("Id"); b.HasIndex("StockMovementId"); b.HasIndex("ItemId"); b.ToTable("StockMovementLines");
        });
        modelBuilder.Entity("UnitFlow360.Core.Entities.Item", b =>
        {
            b.HasOne("UnitFlow360.Core.Entities.ItemCategory", "Category").WithMany("Items")
                .HasForeignKey("CategoryId").OnDelete(DeleteBehavior.Restrict).IsRequired();
            b.Navigation("Category");
        });
        modelBuilder.Entity("UnitFlow360.Core.Entities.SalesOrder", b =>
        {
            b.HasOne("UnitFlow360.Core.Entities.Party", "Party").WithMany()
                .HasForeignKey("PartyId").OnDelete(DeleteBehavior.Restrict).IsRequired();
            b.Navigation("Party");
        });
        modelBuilder.Entity("UnitFlow360.Core.Entities.SalesOrderLine", b =>
        {
            b.HasOne("UnitFlow360.Core.Entities.SalesOrder", "SalesOrder").WithMany("Lines")
                .HasForeignKey("SalesOrderId").OnDelete(DeleteBehavior.Cascade).IsRequired();
            b.HasOne("UnitFlow360.Core.Entities.Item", "Item").WithMany()
                .HasForeignKey("ItemId").OnDelete(DeleteBehavior.Restrict).IsRequired();
            b.Navigation("SalesOrder"); b.Navigation("Item");
        });
        modelBuilder.Entity("UnitFlow360.Core.Entities.StockMovementLine", b =>
        {
            b.HasOne("UnitFlow360.Core.Entities.StockMovement", "StockMovement").WithMany("Lines")
                .HasForeignKey("StockMovementId").OnDelete(DeleteBehavior.Cascade).IsRequired();
            b.HasOne("UnitFlow360.Core.Entities.Item", "Item").WithMany()
                .HasForeignKey("ItemId").OnDelete(DeleteBehavior.Restrict).IsRequired();
            b.Navigation("StockMovement"); b.Navigation("Item");
        });

        modelBuilder.Entity("UnitFlow360.Core.Entities.Item", b =>
        {
            b.HasOne("UnitFlow360.Core.Entities.Supplier", null).WithMany().HasForeignKey("PreferredSupplierId").OnDelete(DeleteBehavior.SetNull);
        });
        modelBuilder.Entity("UnitFlow360.Core.Entities.PurchaseRequestLine", b =>
        {
            b.HasOne("UnitFlow360.Core.Entities.PurchaseRequest", "PurchaseRequest").WithMany("Lines").HasForeignKey("PurchaseRequestId").OnDelete(DeleteBehavior.Cascade).IsRequired();
            b.HasOne("UnitFlow360.Core.Entities.Item", null).WithMany().HasForeignKey("ItemId").OnDelete(DeleteBehavior.Restrict).IsRequired();
            b.Navigation("PurchaseRequest");
        });
        modelBuilder.Entity("UnitFlow360.Core.Entities.SupplierQuotation", b =>
        {
            b.HasOne("UnitFlow360.Core.Entities.PurchaseRequest", null).WithMany().HasForeignKey("PurchaseRequestId").OnDelete(DeleteBehavior.Restrict).IsRequired();
            b.HasOne("UnitFlow360.Core.Entities.Supplier", null).WithMany().HasForeignKey("SupplierId").OnDelete(DeleteBehavior.Restrict).IsRequired();
            b.HasMany("UnitFlow360.Core.Entities.SupplierQuotationLine", "Lines").WithOne("SupplierQuotation").HasForeignKey("SupplierQuotationId").OnDelete(DeleteBehavior.Cascade).IsRequired();
            b.Navigation("Lines");
        });
        modelBuilder.Entity("UnitFlow360.Core.Entities.SupplierQuotationLine", b =>
        {
            b.HasOne("UnitFlow360.Core.Entities.SupplierQuotation", "SupplierQuotation").WithMany("Lines").HasForeignKey("SupplierQuotationId").OnDelete(DeleteBehavior.Cascade).IsRequired();
            b.HasOne("UnitFlow360.Core.Entities.Item", null).WithMany().HasForeignKey("ItemId").OnDelete(DeleteBehavior.Restrict).IsRequired();
            b.Navigation("SupplierQuotation");
        });
        modelBuilder.Entity("UnitFlow360.Core.Entities.PurchaseOrder", b =>
        {
            b.HasOne("UnitFlow360.Core.Entities.Supplier", null).WithMany().HasForeignKey("SupplierId").OnDelete(DeleteBehavior.Restrict).IsRequired();
            b.HasMany("UnitFlow360.Core.Entities.PurchaseOrderLine", "Lines").WithOne("PurchaseOrder").HasForeignKey("PurchaseOrderId").OnDelete(DeleteBehavior.Cascade).IsRequired();
            b.Navigation("Lines");
        });
        modelBuilder.Entity("UnitFlow360.Core.Entities.PurchaseOrderLine", b =>
        {
            b.HasOne("UnitFlow360.Core.Entities.PurchaseOrder", "PurchaseOrder").WithMany("Lines").HasForeignKey("PurchaseOrderId").OnDelete(DeleteBehavior.Cascade).IsRequired();
            b.HasOne("UnitFlow360.Core.Entities.Item", null).WithMany().HasForeignKey("ItemId").OnDelete(DeleteBehavior.Restrict).IsRequired();
            b.Navigation("PurchaseOrder");
        });
        modelBuilder.Entity("UnitFlow360.Core.Entities.GoodsReceipt", b =>
        {
            b.HasOne("UnitFlow360.Core.Entities.PurchaseOrder", null).WithMany().HasForeignKey("PurchaseOrderId").OnDelete(DeleteBehavior.Restrict).IsRequired();
            b.HasMany("UnitFlow360.Core.Entities.GoodsReceiptLine", "Lines").WithOne("GoodsReceipt").HasForeignKey("GoodsReceiptId").OnDelete(DeleteBehavior.Cascade).IsRequired();
            b.Navigation("Lines");
        });
        modelBuilder.Entity("UnitFlow360.Core.Entities.GoodsReceiptLine", b =>
        {
            b.HasOne("UnitFlow360.Core.Entities.GoodsReceipt", "GoodsReceipt").WithMany("Lines").HasForeignKey("GoodsReceiptId").OnDelete(DeleteBehavior.Cascade).IsRequired();
            b.HasOne("UnitFlow360.Core.Entities.PurchaseOrderLine", null).WithMany().HasForeignKey("PurchaseOrderLineId").OnDelete(DeleteBehavior.Restrict).IsRequired();
            b.HasOne("UnitFlow360.Core.Entities.Item", null).WithMany().HasForeignKey("ItemId").OnDelete(DeleteBehavior.Restrict).IsRequired();
            b.Navigation("GoodsReceipt");
        });
        modelBuilder.Entity("UnitFlow360.Core.Entities.PackingDocument", b =>
        {
            b.HasOne("UnitFlow360.Core.Entities.SalesOrder", "SalesOrder").WithMany().HasForeignKey("SalesOrderId").OnDelete(DeleteBehavior.Restrict).IsRequired();
            b.HasMany("UnitFlow360.Core.Entities.PackingLine", "Lines").WithOne("PackingDocument").HasForeignKey("PackingDocumentId").OnDelete(DeleteBehavior.Cascade).IsRequired();
            b.Navigation("SalesOrder"); b.Navigation("Lines");
        });
        modelBuilder.Entity("UnitFlow360.Core.Entities.PackingLine", b =>
        {
            b.HasOne("UnitFlow360.Core.Entities.PackingDocument", "PackingDocument").WithMany("Lines").HasForeignKey("PackingDocumentId").OnDelete(DeleteBehavior.Cascade).IsRequired();
            b.HasOne("UnitFlow360.Core.Entities.SalesOrderLine", null).WithMany().HasForeignKey("SalesOrderLineId").OnDelete(DeleteBehavior.Restrict).IsRequired();
            b.HasOne("UnitFlow360.Core.Entities.Item", null).WithMany().HasForeignKey("ItemId").OnDelete(DeleteBehavior.Restrict).IsRequired();
            b.Navigation("PackingDocument");
        });
        modelBuilder.Entity("UnitFlow360.Core.Entities.CustomerReturn", b =>
        {
            b.HasOne("UnitFlow360.Core.Entities.DispatchDocument", "DispatchDocument").WithMany().HasForeignKey("DispatchDocumentId").OnDelete(DeleteBehavior.Restrict).IsRequired();
            b.HasMany("UnitFlow360.Core.Entities.CustomerReturnLine", "Lines").WithOne("CustomerReturn").HasForeignKey("CustomerReturnId").OnDelete(DeleteBehavior.Cascade).IsRequired();
            b.Navigation("DispatchDocument"); b.Navigation("Lines");
        });
        modelBuilder.Entity("UnitFlow360.Core.Entities.CustomerReturnLine", b =>
        {
            b.HasOne("UnitFlow360.Core.Entities.CustomerReturn", "CustomerReturn").WithMany("Lines").HasForeignKey("CustomerReturnId").OnDelete(DeleteBehavior.Cascade).IsRequired();
            b.HasOne("UnitFlow360.Core.Entities.DispatchLine", null).WithMany().HasForeignKey("DispatchLineId").OnDelete(DeleteBehavior.Restrict).IsRequired();
            b.HasOne("UnitFlow360.Core.Entities.Item", null).WithMany().HasForeignKey("ItemId").OnDelete(DeleteBehavior.Restrict).IsRequired();
            b.Navigation("CustomerReturn");
        });
        modelBuilder.Entity("UnitFlow360.Core.Entities.PurchaseRequest", b => b.Navigation("Lines"));
        modelBuilder.Entity("UnitFlow360.Core.Entities.PurchaseOrder", b => b.Navigation("Lines"));
        modelBuilder.Entity("UnitFlow360.Core.Entities.GoodsReceipt", b => b.Navigation("Lines"));
        modelBuilder.Entity("UnitFlow360.Core.Entities.SupplierQuotation", b => b.Navigation("Lines"));
        modelBuilder.Entity("UnitFlow360.Core.Entities.PackingDocument", b => { b.Navigation("Lines"); b.Navigation("SalesOrder"); });
        modelBuilder.Entity("UnitFlow360.Core.Entities.CustomerReturn", b => { b.Navigation("Lines"); b.Navigation("DispatchDocument"); });

        modelBuilder.Entity("UnitFlow360.Core.Entities.StockMovement", b => b.Navigation("Lines"));
        modelBuilder.Entity("UnitFlow360.Core.Entities.DispatchDocument", b => b.Navigation("Lines"));
        modelBuilder.Entity("UnitFlow360.Core.Entities.ItemCategory", b => b.Navigation("Items"));
        modelBuilder.Entity("UnitFlow360.Core.Entities.Item", b => b.Navigation("Category"));
        modelBuilder.Entity("UnitFlow360.Core.Entities.SalesOrder", b => { b.Navigation("Lines"); b.Navigation("Party"); });
    }
}