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

        modelBuilder.Entity("UnitFlow360.Core.Entities.ProductionExecutionDocument", b =>
        {
            b.Property<int>("Id").ValueGeneratedOnAdd().HasColumnType("INTEGER");
            b.Property<DateTime>("CreatedAtUtc").HasColumnType("TEXT");
            b.Property<DateTime>("DocumentDate").HasColumnType("TEXT");
            b.Property<string>("DocumentNumber").IsRequired().HasMaxLength(30).HasColumnType("TEXT");
            b.Property<string>("DocumentType").IsRequired().HasMaxLength(30).HasColumnType("TEXT");
            b.Property<string>("Notes").HasMaxLength(1000).HasColumnType("TEXT");
            b.Property<int>("ProductionOrderId").HasColumnType("INTEGER");
            b.Property<int>("StockMovementId").HasColumnType("INTEGER");
            b.HasKey("Id");
            b.HasIndex("DocumentNumber").IsUnique();
            b.HasIndex("ProductionOrderId", "DocumentDate");
            b.HasIndex("StockMovementId").IsUnique();
            b.ToTable("ProductionExecutionDocuments");
        });
        modelBuilder.Entity("UnitFlow360.Core.Entities.ProductionExecutionLine", b =>
        {
            b.Property<int>("Id").ValueGeneratedOnAdd().HasColumnType("INTEGER");
            b.Property<int>("ProductionExecutionDocumentId").HasColumnType("INTEGER");
            b.Property<int>("ItemId").HasColumnType("INTEGER");
            b.Property<string>("ItemCodeSnapshot").IsRequired().HasMaxLength(50).HasColumnType("TEXT");
            b.Property<string>("ItemNameSnapshot").IsRequired().HasMaxLength(200).HasColumnType("TEXT");
            b.Property<string>("UnitOfMeasureSnapshot").IsRequired().HasMaxLength(20).HasColumnType("TEXT");
            b.Property<decimal>("Quantity").HasPrecision(18, 3).HasColumnType("TEXT");
            b.HasKey("Id");
            b.HasIndex("ProductionExecutionDocumentId");
            b.HasIndex("ItemId");
            b.ToTable("ProductionExecutionLines");
        });
        modelBuilder.Entity("UnitFlow360.Core.Entities.ProductionExecutionDocument", b =>
        {
            b.HasOne("UnitFlow360.Core.Entities.ProductionOrder", "ProductionOrder").WithMany()
                .HasForeignKey("ProductionOrderId").OnDelete(DeleteBehavior.Restrict).HasConstraintName("FK_ProductionExecutionDocuments_ProductionOrders_ProductionOrderId").IsRequired();
            b.HasOne("UnitFlow360.Core.Entities.StockMovement", null).WithMany()
                .HasForeignKey("StockMovementId").OnDelete(DeleteBehavior.Restrict).IsRequired();
        });
        modelBuilder.Entity("UnitFlow360.Core.Entities.ProductionExecutionLine", b =>
        {
            b.HasOne("UnitFlow360.Core.Entities.ProductionExecutionDocument", "ProductionExecutionDocument").WithMany("Lines")
                .HasForeignKey("ProductionExecutionDocumentId").OnDelete(DeleteBehavior.Cascade).HasConstraintName("FK_ProductionExecutionLines_ProductionExecutionDocuments_ProductionExecutionDocumentId").IsRequired();
            b.HasOne("UnitFlow360.Core.Entities.Item", null).WithMany()
                .HasForeignKey("ItemId").OnDelete(DeleteBehavior.Restrict).IsRequired();
            b.Navigation("ProductionExecutionDocument");
        });

        modelBuilder.Entity("UnitFlow360.Core.Entities.BillOfMaterial", b =>
        {
            b.Property<int>("Id").ValueGeneratedOnAdd().HasColumnType("INTEGER");
            b.Property<DateTime>("CreatedAtUtc").HasColumnType("TEXT");
            b.Property<DateTime>("EffectiveFrom").HasColumnType("TEXT");
            b.Property<DateTime?>("EffectiveTo").HasColumnType("TEXT");
            b.Property<int>("FinishedItemId").HasColumnType("INTEGER");
            b.Property<string>("FinishedItemCodeSnapshot").IsRequired().HasMaxLength(50).HasColumnType("TEXT");
            b.Property<string>("FinishedItemNameSnapshot").IsRequired().HasMaxLength(200).HasColumnType("TEXT");
            b.Property<string>("RevisionCode").IsRequired().HasMaxLength(20).HasColumnType("TEXT");
            b.Property<string>("Status").IsRequired().HasMaxLength(20).HasColumnType("TEXT");
            b.Property<string>("Notes").HasMaxLength(1000).HasColumnType("TEXT");
            b.HasKey("Id");
            b.HasIndex("FinishedItemId", "RevisionCode").IsUnique();
            b.HasIndex("FinishedItemId", "Status");
            b.ToTable("BillOfMaterials");
        });
        modelBuilder.Entity("UnitFlow360.Core.Entities.BillOfMaterialLine", b =>
        {
            b.Property<int>("Id").ValueGeneratedOnAdd().HasColumnType("INTEGER");
            b.Property<int>("BillOfMaterialId").HasColumnType("INTEGER");
            b.Property<int>("ComponentItemId").HasColumnType("INTEGER");
            b.Property<string>("ComponentItemCodeSnapshot").IsRequired().HasMaxLength(50).HasColumnType("TEXT");
            b.Property<string>("ComponentItemNameSnapshot").IsRequired().HasMaxLength(200).HasColumnType("TEXT");
            b.Property<string>("UnitOfMeasureSnapshot").IsRequired().HasMaxLength(20).HasColumnType("TEXT");
            b.Property<decimal>("QuantityPer").HasPrecision(18, 3).HasColumnType("TEXT");
            b.Property<decimal>("ScrapPercent").HasPrecision(5, 2).HasColumnType("TEXT");
            b.Property<string>("Notes").HasMaxLength(500).HasColumnType("TEXT");
            b.HasKey("Id");
            b.HasIndex("BillOfMaterialId");
            b.HasIndex("ComponentItemId");
            b.ToTable("BillOfMaterialLines");
        });
        modelBuilder.Entity("UnitFlow360.Core.Entities.ProductionOrder", b =>
        {
            b.Property<int>("Id").ValueGeneratedOnAdd().HasColumnType("INTEGER");
            b.Property<string>("OrderNumber").IsRequired().HasMaxLength(30).HasColumnType("TEXT");
            b.Property<int>("FinishedItemId").HasColumnType("INTEGER");
            b.Property<int>("BillOfMaterialId").HasColumnType("INTEGER");
            b.Property<string>("FinishedItemCodeSnapshot").IsRequired().HasMaxLength(50).HasColumnType("TEXT");
            b.Property<string>("FinishedItemNameSnapshot").IsRequired().HasMaxLength(200).HasColumnType("TEXT");
            b.Property<string>("BomRevisionSnapshot").IsRequired().HasMaxLength(20).HasColumnType("TEXT");
            b.Property<decimal>("PlannedQuantity").HasPrecision(18, 3).HasColumnType("TEXT");
            b.Property<DateTime>("PlannedStartDate").HasColumnType("TEXT");
            b.Property<DateTime?>("RequiredByDate").HasColumnType("TEXT");
            b.Property<string>("Status").IsRequired().HasMaxLength(20).HasColumnType("TEXT");
            b.Property<string>("Notes").HasMaxLength(1000).HasColumnType("TEXT");
            b.Property<DateTime>("CreatedAtUtc").HasColumnType("TEXT");
            b.Property<DateTime?>("UpdatedAtUtc").HasColumnType("TEXT");
            b.HasKey("Id");
            b.HasIndex("OrderNumber").IsUnique();
            b.HasIndex("FinishedItemId");
            b.HasIndex("BillOfMaterialId");
            b.HasIndex("Status", "PlannedStartDate");
            b.ToTable("ProductionOrders");
        });
        modelBuilder.Entity("UnitFlow360.Core.Entities.BillOfMaterial", b =>
        {
            b.HasOne("UnitFlow360.Core.Entities.Item", null).WithMany()
                .HasForeignKey("FinishedItemId").OnDelete(DeleteBehavior.Restrict).IsRequired();
        });
        modelBuilder.Entity("UnitFlow360.Core.Entities.BillOfMaterialLine", b =>
        {
            b.HasOne("UnitFlow360.Core.Entities.BillOfMaterial", "BillOfMaterial").WithMany("Lines")
                .HasForeignKey("BillOfMaterialId").OnDelete(DeleteBehavior.Cascade).IsRequired();
            b.HasOne("UnitFlow360.Core.Entities.Item", null).WithMany()
                .HasForeignKey("ComponentItemId").OnDelete(DeleteBehavior.Restrict).IsRequired();
            b.Navigation("BillOfMaterial");
        });
        modelBuilder.Entity("UnitFlow360.Core.Entities.ProductionOrder", b =>
        {
            b.HasOne("UnitFlow360.Core.Entities.BillOfMaterial", null).WithMany()
                .HasForeignKey("BillOfMaterialId").OnDelete(DeleteBehavior.Restrict).IsRequired();
            b.HasOne("UnitFlow360.Core.Entities.Item", null).WithMany()
                .HasForeignKey("FinishedItemId").OnDelete(DeleteBehavior.Restrict).IsRequired();
        });

        modelBuilder.Entity("UnitFlow360.Core.Entities.PriceListEntry", b =>
        {
            b.Property<int>("Id").ValueGeneratedOnAdd().HasColumnType("INTEGER");
            b.Property<DateTime>("CreatedAtUtc").HasColumnType("TEXT");
            b.Property<int>("ItemId").HasColumnType("INTEGER");
            b.Property<string>("PriceListName").UseCollation("NOCASE").IsRequired().HasMaxLength(100).HasColumnType("TEXT");
            b.Property<decimal>("UnitPrice").HasPrecision(18, 2).HasColumnType("TEXT");
            b.Property<DateTime?>("UpdatedAtUtc").HasColumnType("TEXT");
            b.HasKey("Id");
            b.HasIndex("ItemId");
            b.HasIndex("PriceListName", "ItemId").IsUnique();
            b.ToTable("PriceListEntries");
        });
        modelBuilder.Entity("UnitFlow360.Core.Entities.ItemCategory", b =>
        {
            b.Property<int>("Id").ValueGeneratedOnAdd().HasColumnType("INTEGER");
            b.Property<DateTime>("CreatedAtUtc").HasColumnType("TEXT");
            b.Property<string>("Description").HasMaxLength(500).HasColumnType("TEXT");
            b.Property<bool>("IsActive").HasColumnType("INTEGER");
            b.Property<string>("Name").IsRequired().HasMaxLength(100).HasColumnType("TEXT");
            b.HasKey("Id"); b.HasIndex("Name").IsUnique(); b.ToTable("ItemCategories");
        });
        modelBuilder.Entity("UnitFlow360.Core.Entities.PriceListEntry", b =>
        {
            b.HasOne("UnitFlow360.Core.Entities.Item", null).WithMany()
                .HasForeignKey("ItemId").OnDelete(DeleteBehavior.Restrict).IsRequired();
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
            b.Property<decimal>("ReorderLevel").HasPrecision(18, 3).HasColumnType("TEXT");
            b.Property<decimal>("TargetStockLevel").HasPrecision(18, 3).HasColumnType("TEXT");
            b.Property<string>("UnitOfMeasure").IsRequired().HasMaxLength(20).HasColumnType("TEXT");
            b.Property<DateTime?>("UpdatedAtUtc").HasColumnType("TEXT");
            b.HasKey("Id"); b.HasIndex("CategoryId"); b.HasIndex("Code").IsUnique(); b.ToTable("Items");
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

        modelBuilder.Entity("UnitFlow360.Core.Entities.PurchaseRequest", b =>
        {
            b.Property<int>("Id").ValueGeneratedOnAdd().HasColumnType("INTEGER");
            b.Property<DateTime>("CreatedAtUtc").HasColumnType("TEXT");
            b.Property<string>("Notes").HasMaxLength(1000).HasColumnType("TEXT");
            b.Property<string>("PurchaseOrderNumber").HasMaxLength(30).HasColumnType("TEXT");
            b.Property<DateTime?>("RequiredByDate").HasColumnType("TEXT");
            b.Property<DateTime>("RequestDate").HasColumnType("TEXT");
            b.Property<string>("RequestNumber").IsRequired().HasMaxLength(30).HasColumnType("TEXT");
            b.Property<string>("Status").IsRequired().HasMaxLength(20).HasColumnType("TEXT");
            b.Property<DateTime?>("UpdatedAtUtc").HasColumnType("TEXT");
            b.HasKey("Id");
            b.HasIndex("RequestNumber").IsUnique();
            b.HasIndex("Status", "RequestDate");
            b.ToTable("PurchaseRequests");
        });
        modelBuilder.Entity("UnitFlow360.Core.Entities.PurchaseRequestLine", b =>
        {
            b.Property<int>("Id").ValueGeneratedOnAdd().HasColumnType("INTEGER");
            b.Property<int>("ItemId").HasColumnType("INTEGER");
            b.Property<string>("ItemCodeSnapshot").IsRequired().HasMaxLength(50).HasColumnType("TEXT");
            b.Property<string>("ItemNameSnapshot").IsRequired().HasMaxLength(200).HasColumnType("TEXT");
            b.Property<string>("Purpose").HasMaxLength(300).HasColumnType("TEXT");
            b.Property<int>("PurchaseRequestId").HasColumnType("INTEGER");
            b.Property<decimal>("RequestedQuantity").HasPrecision(18, 3).HasColumnType("TEXT");
            b.Property<string>("UnitOfMeasureSnapshot").IsRequired().HasMaxLength(20).HasColumnType("TEXT");
            b.HasKey("Id");
            b.HasIndex("ItemId");
            b.HasIndex("PurchaseRequestId");
            b.ToTable("PurchaseRequestLines");
        });
        modelBuilder.Entity("UnitFlow360.Core.Entities.PurchaseOrder", b =>
        {
            b.Property<int>("Id").ValueGeneratedOnAdd().HasColumnType("INTEGER");
            b.Property<string>("OrderNumber").IsRequired().HasMaxLength(30).HasColumnType("TEXT");
            b.Property<DateTime>("OrderDate").HasColumnType("TEXT");
            b.Property<DateTime?>("ExpectedDate").HasColumnType("TEXT");
            b.Property<int>("SupplierId").HasColumnType("INTEGER");
            b.Property<string>("SupplierCodeSnapshot").IsRequired().HasMaxLength(30).HasColumnType("TEXT");
            b.Property<string>("SupplierNameSnapshot").IsRequired().HasMaxLength(150).HasColumnType("TEXT");
            b.Property<string>("Status").IsRequired().HasMaxLength(20).HasColumnType("TEXT");
            b.Property<string>("SupplierReference").HasMaxLength(100).HasColumnType("TEXT");
            b.Property<string>("Notes").HasMaxLength(1000).HasColumnType("TEXT");
            b.Property<DateTime>("CreatedAtUtc").HasColumnType("TEXT");
            b.Property<DateTime?>("UpdatedAtUtc").HasColumnType("TEXT");
            b.HasKey("Id"); b.HasIndex("OrderNumber").IsUnique(); b.HasIndex("SupplierId", "OrderDate"); b.ToTable("PurchaseOrders");
        });
        modelBuilder.Entity("UnitFlow360.Core.Entities.PurchaseOrderLine", b =>
        {
            b.Property<int>("Id").ValueGeneratedOnAdd().HasColumnType("INTEGER");
            b.Property<int>("PurchaseOrderId").HasColumnType("INTEGER");
            b.Property<int>("ItemId").HasColumnType("INTEGER");
            b.Property<string>("ItemCodeSnapshot").IsRequired().HasMaxLength(50).HasColumnType("TEXT");
            b.Property<string>("ItemNameSnapshot").IsRequired().HasMaxLength(200).HasColumnType("TEXT");
            b.Property<string>("UnitOfMeasureSnapshot").IsRequired().HasMaxLength(20).HasColumnType("TEXT");
            b.Property<decimal>("OrderedQuantity").HasPrecision(18, 3).HasColumnType("TEXT");
            b.Property<decimal>("UnitCost").HasPrecision(18, 2).HasColumnType("TEXT");
            b.HasKey("Id"); b.HasIndex("PurchaseOrderId"); b.HasIndex("ItemId"); b.ToTable("PurchaseOrderLines");
        });
        modelBuilder.Entity("UnitFlow360.Core.Entities.GoodsReceipt", b =>
        {
            b.Property<int>("Id").ValueGeneratedOnAdd().HasColumnType("INTEGER");
            b.Property<string>("ReceiptNumber").IsRequired().HasMaxLength(30).HasColumnType("TEXT");
            b.Property<DateTime>("ReceiptDate").HasColumnType("TEXT");
            b.Property<int>("PurchaseOrderId").HasColumnType("INTEGER");
            b.Property<string>("PurchaseOrderNumberSnapshot").IsRequired().HasMaxLength(30).HasColumnType("TEXT");
            b.Property<int>("SupplierId").HasColumnType("INTEGER");
            b.Property<string>("SupplierNameSnapshot").IsRequired().HasMaxLength(150).HasColumnType("TEXT");
            b.Property<string>("SupplierChallanNumber").HasMaxLength(100).HasColumnType("TEXT");
            b.Property<string>("Status").IsRequired().HasMaxLength(20).HasColumnType("TEXT");
            b.Property<string>("Notes").HasMaxLength(1000).HasColumnType("TEXT");
            b.Property<DateTime>("CreatedAtUtc").HasColumnType("TEXT");
            b.HasKey("Id"); b.HasIndex("ReceiptNumber").IsUnique(); b.HasIndex("PurchaseOrderId"); b.HasIndex("SupplierId"); b.ToTable("GoodsReceipts");
        });
        modelBuilder.Entity("UnitFlow360.Core.Entities.GoodsReceiptLine", b =>
        {
            b.Property<int>("Id").ValueGeneratedOnAdd().HasColumnType("INTEGER");
            b.Property<int>("GoodsReceiptId").HasColumnType("INTEGER");
            b.Property<int>("PurchaseOrderLineId").HasColumnType("INTEGER");
            b.Property<int>("ItemId").HasColumnType("INTEGER");
            b.Property<string>("ItemCodeSnapshot").IsRequired().HasMaxLength(50).HasColumnType("TEXT");
            b.Property<string>("ItemNameSnapshot").IsRequired().HasMaxLength(200).HasColumnType("TEXT");
            b.Property<string>("UnitOfMeasureSnapshot").IsRequired().HasMaxLength(20).HasColumnType("TEXT");
            b.Property<decimal>("AcceptedQuantity").HasPrecision(18, 3).HasColumnType("TEXT");
            b.Property<decimal>("RejectedQuantity").HasPrecision(18, 3).HasColumnType("TEXT");
            b.Property<string>("RejectionReason").HasMaxLength(500).HasColumnType("TEXT");
            b.HasKey("Id"); b.HasIndex("GoodsReceiptId"); b.HasIndex("PurchaseOrderLineId"); b.HasIndex("ItemId"); b.ToTable("GoodsReceiptLines");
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
        modelBuilder.Entity("UnitFlow360.Core.Entities.DispatchStatusUpdate", b =>
        {
            b.Property<int>("Id").ValueGeneratedOnAdd().HasColumnType("INTEGER");
            b.Property<int>("DispatchDocumentId").HasColumnType("INTEGER");
            b.Property<string>("Status").IsRequired().HasMaxLength(30).HasColumnType("TEXT");
            b.Property<DateTime>("UpdatedAtUtc").HasColumnType("TEXT");
            b.Property<string>("ReceivedBy").HasMaxLength(150).HasColumnType("TEXT");
            b.Property<string>("Notes").HasMaxLength(500).HasColumnType("TEXT");
            b.HasKey("Id"); b.HasIndex("DispatchDocumentId", "UpdatedAtUtc"); b.ToTable("DispatchStatusUpdates");
        });
        modelBuilder.Entity("UnitFlow360.Core.Entities.DispatchLine", b =>
        {
            b.Property<int>("Id").ValueGeneratedOnAdd().HasColumnType("INTEGER");
            b.Property<int>("DispatchDocumentId").HasColumnType("INTEGER");
            b.Property<int>("SalesOrderLineId").HasColumnType("INTEGER");
            b.Property<int?>("PackingLineId").HasColumnType("INTEGER");
            b.Property<int>("ItemId").HasColumnType("INTEGER");
            b.Property<string>("ItemCodeSnapshot").IsRequired().HasMaxLength(50).HasColumnType("TEXT");
            b.Property<string>("ItemNameSnapshot").IsRequired().HasMaxLength(200).HasColumnType("TEXT");
            b.Property<string>("UnitOfMeasureSnapshot").IsRequired().HasMaxLength(20).HasColumnType("TEXT");
            b.Property<decimal>("Quantity").HasPrecision(18, 3).HasColumnType("TEXT");
            b.HasKey("Id"); b.HasIndex("DispatchDocumentId"); b.HasIndex("SalesOrderLineId"); b.HasIndex("PackingLineId"); b.HasIndex("ItemId"); b.ToTable("DispatchLines");
        });
        modelBuilder.Entity("UnitFlow360.Core.Entities.PackingDocument", b =>
        {
            b.Property<int>("Id").ValueGeneratedOnAdd().HasColumnType("INTEGER");
            b.Property<string>("PackingNumber").IsRequired().HasMaxLength(30).HasColumnType("TEXT");
            b.Property<DateTime>("PackingDate").HasColumnType("TEXT");
            b.Property<int>("SalesOrderId").HasColumnType("INTEGER");
            b.Property<int>("PartyId").HasColumnType("INTEGER");
            b.Property<string>("PartyCodeSnapshot").IsRequired().HasMaxLength(30).HasColumnType("TEXT");
            b.Property<string>("PartyNameSnapshot").IsRequired().HasMaxLength(150).HasColumnType("TEXT");
            b.Property<string>("Status").IsRequired().HasMaxLength(20).HasColumnType("TEXT");
            b.Property<string>("Notes").HasMaxLength(1000).HasColumnType("TEXT");
            b.Property<DateTime>("CreatedAtUtc").HasColumnType("TEXT");
            b.HasKey("Id"); b.HasIndex("PackingNumber").IsUnique(); b.HasIndex("SalesOrderId", "PackingDate"); b.HasIndex("PartyId"); b.ToTable("PackingDocuments");
        });
        modelBuilder.Entity("UnitFlow360.Core.Entities.PackingLine", b =>
        {
            b.Property<int>("Id").ValueGeneratedOnAdd().HasColumnType("INTEGER");
            b.Property<int>("PackingDocumentId").HasColumnType("INTEGER");
            b.Property<int>("SalesOrderLineId").HasColumnType("INTEGER");
            b.Property<int>("ItemId").HasColumnType("INTEGER");
            b.Property<string>("ItemCodeSnapshot").IsRequired().HasMaxLength(50).HasColumnType("TEXT");
            b.Property<string>("ItemNameSnapshot").IsRequired().HasMaxLength(200).HasColumnType("TEXT");
            b.Property<string>("UnitOfMeasureSnapshot").IsRequired().HasMaxLength(20).HasColumnType("TEXT");
            b.Property<decimal>("Quantity").HasPrecision(18, 3).HasColumnType("TEXT");
            b.HasKey("Id"); b.HasIndex("PackingDocumentId"); b.HasIndex("SalesOrderLineId"); b.HasIndex("ItemId"); b.ToTable("PackingLines");
        });


        
        
        modelBuilder.Entity("UnitFlow360.Core.Entities.SupplierQuotation", b =>
        {
            b.Property<int>("Id").ValueGeneratedOnAdd().HasColumnType("INTEGER");
            b.Property<DateTime>("CreatedAtUtc").HasColumnType("TEXT");
            b.Property<int?>("DeliveryLeadTimeDays").HasColumnType("INTEGER");
            b.Property<decimal>("FreightCharges").HasPrecision(18, 2).HasColumnType("TEXT");
            b.Property<string>("Notes").HasMaxLength(1000).HasColumnType("TEXT");
            b.Property<string>("PaymentTerms").HasMaxLength(100).HasColumnType("TEXT");
            b.Property<int>("PurchaseRequestId").HasColumnType("INTEGER");
            b.Property<DateTime>("QuotationDate").HasColumnType("TEXT");
            b.Property<string>("QuotationNumber").IsRequired().HasMaxLength(30).HasColumnType("TEXT");
            b.Property<string>("Status").IsRequired().HasMaxLength(20).HasColumnType("TEXT");
            b.Property<decimal>("OtherCharges").HasPrecision(18, 2).HasColumnType("TEXT");
            b.Property<int>("SupplierId").HasColumnType("INTEGER");
            b.Property<string>("SupplierCodeSnapshot").IsRequired().HasMaxLength(30).HasColumnType("TEXT");
            b.Property<string>("SupplierNameSnapshot").IsRequired().HasMaxLength(150).HasColumnType("TEXT");
            b.Property<DateTime?>("ValidUntil").HasColumnType("TEXT");
            b.HasKey("Id");
            b.HasIndex("PurchaseRequestId", "SupplierId");
            b.HasIndex("SupplierId");
            b.HasIndex("QuotationNumber").IsUnique();
            b.ToTable("SupplierQuotations");
        });
        modelBuilder.Entity("UnitFlow360.Core.Entities.SupplierQuotationLine", b =>
        {
            b.Property<int>("Id").ValueGeneratedOnAdd().HasColumnType("INTEGER");
            b.Property<int>("ItemId").HasColumnType("INTEGER");
            b.Property<string>("ItemCodeSnapshot").IsRequired().HasMaxLength(50).HasColumnType("TEXT");
            b.Property<string>("ItemNameSnapshot").IsRequired().HasMaxLength(200).HasColumnType("TEXT");
            b.Property<int>("PurchaseRequestLineId").HasColumnType("INTEGER");
            b.Property<decimal>("QuotedQuantity").HasPrecision(18, 3).HasColumnType("TEXT");
            b.Property<int>("SupplierQuotationId").HasColumnType("INTEGER");
            b.Property<decimal>("TaxPercent").HasPrecision(5, 2).HasColumnType("TEXT");
            b.Property<string>("UnitOfMeasureSnapshot").IsRequired().HasMaxLength(20).HasColumnType("TEXT");
            b.Property<decimal>("UnitRate").HasPrecision(18, 2).HasColumnType("TEXT");
            b.HasKey("Id");
            b.HasIndex("ItemId");
            b.HasIndex("PurchaseRequestLineId");
            b.HasIndex("SupplierQuotationId");
            b.ToTable("SupplierQuotationLines");
        });
        modelBuilder.Entity("UnitFlow360.Core.Entities.PartyMaterialReturn", b =>
        {
            b.Property<int>("Id").ValueGeneratedOnAdd().HasColumnType("INTEGER");
            b.Property<DateTime>("CreatedAtUtc").HasColumnType("TEXT");
            b.Property<string>("Notes").HasMaxLength(1000).HasColumnType("TEXT");
            b.Property<int>("PartyId").HasColumnType("INTEGER");
            b.Property<string>("PartyCodeSnapshot").IsRequired().HasMaxLength(30).HasColumnType("TEXT");
            b.Property<string>("PartyNameSnapshot").IsRequired().HasMaxLength(150).HasColumnType("TEXT");
            b.Property<string>("Reference").HasMaxLength(100).HasColumnType("TEXT");
            b.Property<string>("ReturnNumber").IsRequired().HasMaxLength(30).HasColumnType("TEXT");
            b.Property<DateTime>("ReturnDate").HasColumnType("TEXT");
            b.HasKey("Id");
            b.HasIndex("PartyId", "ReturnDate");
            b.HasIndex("ReturnNumber").IsUnique();
            b.ToTable("PartyMaterialReturns");
        });
        modelBuilder.Entity("UnitFlow360.Core.Entities.PartyMaterialReturnLine", b =>
        {
            b.Property<int>("Id").ValueGeneratedOnAdd().HasColumnType("INTEGER");
            b.Property<int>("DispatchLineId").HasColumnType("INTEGER");
            b.Property<int>("ItemId").HasColumnType("INTEGER");
            b.Property<string>("ItemCodeSnapshot").IsRequired().HasMaxLength(50).HasColumnType("TEXT");
            b.Property<string>("ItemNameSnapshot").IsRequired().HasMaxLength(200).HasColumnType("TEXT");
            b.Property<int>("PartyMaterialReturnId").HasColumnType("INTEGER");
            b.Property<decimal>("Quantity").HasPrecision(18, 3).HasColumnType("TEXT");
            b.Property<string>("Disposition").IsRequired().HasMaxLength(20).HasColumnType("TEXT");
            b.Property<string>("UnitOfMeasureSnapshot").IsRequired().HasMaxLength(20).HasColumnType("TEXT");
            b.HasKey("Id");
            b.HasIndex("DispatchLineId");
            b.HasIndex("ItemId");
            b.HasIndex("PartyMaterialReturnId");
            b.ToTable("PartyMaterialReturnLines");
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

        
        
        modelBuilder.Entity("UnitFlow360.Core.Entities.SupplierQuotation", b =>
        {
            b.HasOne("UnitFlow360.Core.Entities.PurchaseRequest", "PurchaseRequest").WithMany()
                .HasForeignKey("PurchaseRequestId").OnDelete(DeleteBehavior.Restrict).IsRequired();
            b.HasOne("UnitFlow360.Core.Entities.Supplier", null).WithMany()
                .HasForeignKey("SupplierId").OnDelete(DeleteBehavior.Restrict).IsRequired();
            b.Navigation("PurchaseRequest");
        });
        modelBuilder.Entity("UnitFlow360.Core.Entities.SupplierQuotationLine", b =>
        {
            b.HasOne("UnitFlow360.Core.Entities.Item", null).WithMany()
                .HasForeignKey("ItemId").OnDelete(DeleteBehavior.Restrict).IsRequired();
            b.HasOne("UnitFlow360.Core.Entities.PurchaseRequestLine", null).WithMany()
                .HasForeignKey("PurchaseRequestLineId").OnDelete(DeleteBehavior.Restrict).HasConstraintName("FK_SupplierQuotationLines_PurchaseRequestLines_PurchaseRequestLineId").IsRequired();
            b.HasOne("UnitFlow360.Core.Entities.SupplierQuotation", "SupplierQuotation").WithMany("Lines")
                .HasForeignKey("SupplierQuotationId").OnDelete(DeleteBehavior.Cascade).IsRequired();
            b.Navigation("SupplierQuotation");
        });
        modelBuilder.Entity("UnitFlow360.Core.Entities.PartyMaterialReturn", b =>
        {
            b.HasOne("UnitFlow360.Core.Entities.Party", null).WithMany()
                .HasForeignKey("PartyId").OnDelete(DeleteBehavior.Restrict).IsRequired();
        });
        modelBuilder.Entity("UnitFlow360.Core.Entities.PartyMaterialReturnLine", b =>
        {
            b.HasOne("UnitFlow360.Core.Entities.DispatchLine", null).WithMany()
                .HasForeignKey("DispatchLineId").OnDelete(DeleteBehavior.Restrict).IsRequired();
            b.HasOne("UnitFlow360.Core.Entities.Item", null).WithMany()
                .HasForeignKey("ItemId").OnDelete(DeleteBehavior.Restrict).IsRequired();
            b.HasOne("UnitFlow360.Core.Entities.PartyMaterialReturn", "PartyMaterialReturn").WithMany("Lines")
                .HasForeignKey("PartyMaterialReturnId").OnDelete(DeleteBehavior.Cascade).HasConstraintName("FK_PartyMaterialReturnLines_PartyMaterialReturns_PartyMaterialReturnId").IsRequired();
            b.Navigation("PartyMaterialReturn");
        });

        modelBuilder.Entity("UnitFlow360.Core.Entities.PurchaseRequestLine", b =>
        {
            b.HasOne("UnitFlow360.Core.Entities.Item", null).WithMany()
                .HasForeignKey("ItemId").OnDelete(DeleteBehavior.Restrict).IsRequired();
            b.HasOne("UnitFlow360.Core.Entities.PurchaseRequest", "PurchaseRequest").WithMany("Lines")
                .HasForeignKey("PurchaseRequestId").OnDelete(DeleteBehavior.Cascade).IsRequired();
            b.Navigation("PurchaseRequest");
        });
        modelBuilder.Entity("UnitFlow360.Core.Entities.PurchaseOrder", b =>
        {
            b.HasOne("UnitFlow360.Core.Entities.Supplier", null).WithMany()
                .HasForeignKey("SupplierId").OnDelete(DeleteBehavior.Restrict).IsRequired();
        });
        modelBuilder.Entity("UnitFlow360.Core.Entities.PurchaseOrderLine", b =>
        {
            b.HasOne("UnitFlow360.Core.Entities.PurchaseOrder", "PurchaseOrder").WithMany("Lines")
                .HasForeignKey("PurchaseOrderId").OnDelete(DeleteBehavior.Cascade).IsRequired();
            b.HasOne("UnitFlow360.Core.Entities.Item", null).WithMany()
                .HasForeignKey("ItemId").OnDelete(DeleteBehavior.Restrict).IsRequired();
            b.Navigation("PurchaseOrder");
        });
        modelBuilder.Entity("UnitFlow360.Core.Entities.GoodsReceipt", b =>
        {
            b.HasOne("UnitFlow360.Core.Entities.PurchaseOrder", "PurchaseOrder").WithMany()
                .HasForeignKey("PurchaseOrderId").OnDelete(DeleteBehavior.Restrict).IsRequired();
            b.HasOne("UnitFlow360.Core.Entities.Supplier", null).WithMany()
                .HasForeignKey("SupplierId").OnDelete(DeleteBehavior.Restrict).IsRequired();
            b.Navigation("PurchaseOrder");
        });
        modelBuilder.Entity("UnitFlow360.Core.Entities.GoodsReceiptLine", b =>
        {
            b.HasOne("UnitFlow360.Core.Entities.GoodsReceipt", "GoodsReceipt").WithMany("Lines")
                .HasForeignKey("GoodsReceiptId").OnDelete(DeleteBehavior.Cascade).IsRequired();
            b.HasOne("UnitFlow360.Core.Entities.PurchaseOrderLine", null).WithMany()
                .HasForeignKey("PurchaseOrderLineId").OnDelete(DeleteBehavior.Restrict).IsRequired();
            b.HasOne("UnitFlow360.Core.Entities.Item", null).WithMany()
                .HasForeignKey("ItemId").OnDelete(DeleteBehavior.Restrict).IsRequired();
            b.Navigation("GoodsReceipt");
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
            b.HasOne("UnitFlow360.Core.Entities.PackingLine", "PackingLine").WithMany()
                .HasForeignKey("PackingLineId").OnDelete(DeleteBehavior.Restrict);
            b.Navigation("DispatchDocument"); b.Navigation("SalesOrderLine"); b.Navigation("PackingLine");
        });
        modelBuilder.Entity("UnitFlow360.Core.Entities.DispatchStatusUpdate", b =>
        {
            b.HasOne("UnitFlow360.Core.Entities.DispatchDocument", "DispatchDocument").WithMany()
                .HasForeignKey("DispatchDocumentId").OnDelete(DeleteBehavior.Restrict).IsRequired();
            b.Navigation("DispatchDocument");
        });
        modelBuilder.Entity("UnitFlow360.Core.Entities.PackingDocument", b =>
        {
            b.HasOne("UnitFlow360.Core.Entities.SalesOrder", "SalesOrder").WithMany()
                .HasForeignKey("SalesOrderId").OnDelete(DeleteBehavior.Restrict).IsRequired();
            b.HasOne("UnitFlow360.Core.Entities.Party", null).WithMany()
                .HasForeignKey("PartyId").OnDelete(DeleteBehavior.Restrict).IsRequired();
            b.Navigation("SalesOrder");
        });
        modelBuilder.Entity("UnitFlow360.Core.Entities.PackingLine", b =>
        {
            b.HasOne("UnitFlow360.Core.Entities.PackingDocument", "PackingDocument").WithMany("Lines")
                .HasForeignKey("PackingDocumentId").OnDelete(DeleteBehavior.Cascade).IsRequired();
            b.HasOne("UnitFlow360.Core.Entities.SalesOrderLine", "SalesOrderLine").WithMany()
                .HasForeignKey("SalesOrderLineId").OnDelete(DeleteBehavior.Restrict).IsRequired();
            b.HasOne("UnitFlow360.Core.Entities.Item", null).WithMany()
                .HasForeignKey("ItemId").OnDelete(DeleteBehavior.Restrict).IsRequired();
            b.Navigation("PackingDocument"); b.Navigation("SalesOrderLine");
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
        modelBuilder.Entity("UnitFlow360.Core.Entities.BillOfMaterial", b => b.Navigation("Lines"));
        modelBuilder.Entity("UnitFlow360.Core.Entities.ProductionExecutionDocument", b => b.Navigation("ProductionOrder"));
        modelBuilder.Entity("UnitFlow360.Core.Entities.ProductionExecutionDocument", b => b.Navigation("Lines"));
        modelBuilder.Entity("UnitFlow360.Core.Entities.PurchaseRequest", b => b.Navigation("Lines"));
        modelBuilder.Entity("UnitFlow360.Core.Entities.SupplierQuotation", b => b.Navigation("Lines"));
        modelBuilder.Entity("UnitFlow360.Core.Entities.PartyMaterialReturn", b => b.Navigation("Lines"));
        modelBuilder.Entity("UnitFlow360.Core.Entities.PurchaseOrder", b => b.Navigation("Lines"));
        modelBuilder.Entity("UnitFlow360.Core.Entities.GoodsReceipt", b => b.Navigation("Lines"));
        modelBuilder.Entity("UnitFlow360.Core.Entities.StockMovement", b => b.Navigation("Lines"));
        modelBuilder.Entity("UnitFlow360.Core.Entities.DispatchDocument", b => b.Navigation("Lines"));
        modelBuilder.Entity("UnitFlow360.Core.Entities.PackingDocument", b => b.Navigation("Lines"));
        modelBuilder.Entity("UnitFlow360.Core.Entities.ItemCategory", b => b.Navigation("Items"));
        modelBuilder.Entity("UnitFlow360.Core.Entities.Item", b => b.Navigation("Category"));
        modelBuilder.Entity("UnitFlow360.Core.Entities.SalesOrder", b => { b.Navigation("Lines"); b.Navigation("Party"); });

modelBuilder.Entity("UnitFlow360.Core.Entities.SupplierMaterialReturn", b =>
        {
            b.HasOne("UnitFlow360.Core.Entities.Supplier", null).WithMany()
                .HasForeignKey("SupplierId").OnDelete(DeleteBehavior.Restrict).IsRequired();
        });

modelBuilder.Entity("UnitFlow360.Core.Entities.SupplierMaterialReturn", b =>
        {
            b.Property<int>("Id").ValueGeneratedOnAdd().HasColumnType("INTEGER");
            b.Property<DateTime>("CreatedAtUtc").HasColumnType("TEXT");
            b.Property<string>("Notes").HasMaxLength(1000).HasColumnType("TEXT");
            b.Property<DateTime>("ReturnDate").HasColumnType("TEXT");
            b.Property<string>("ReturnNumber").IsRequired().HasMaxLength(30).HasColumnType("TEXT");
            b.Property<string>("ReplacementPurchaseOrderNumber").HasMaxLength(30).HasColumnType("TEXT");
            b.Property<string>("ReplacementStatus").IsRequired().HasMaxLength(20).HasColumnType("TEXT");
            b.Property<string>("Status").IsRequired().HasMaxLength(20).HasColumnType("TEXT");
            b.Property<int>("SupplierId").HasColumnType("INTEGER");
            b.Property<string>("SupplierCodeSnapshot").IsRequired().HasMaxLength(30).HasColumnType("TEXT");
            b.Property<string>("SupplierNameSnapshot").IsRequired().HasMaxLength(150).HasColumnType("TEXT");
            b.Property<string>("SupplierReference").HasMaxLength(100).HasColumnType("TEXT");
            b.HasKey("Id");
            b.HasIndex("SupplierId");
            b.HasIndex("ReturnNumber").IsUnique();
            b.ToTable("SupplierMaterialReturns");
        });

modelBuilder.Entity("UnitFlow360.Core.Entities.SupplierMaterialReturnLine", b =>
        {
            b.HasOne("UnitFlow360.Core.Entities.GoodsReceiptLine", null).WithMany()
                .HasForeignKey("GoodsReceiptLineId").OnDelete(DeleteBehavior.Restrict).IsRequired()
                .HasConstraintName("FK_SupplierMaterialReturnLines_GoodsReceiptLines_GoodsReceiptLi~");
            b.HasOne("UnitFlow360.Core.Entities.Item", null).WithMany()
                .HasForeignKey("ItemId").OnDelete(DeleteBehavior.Restrict).IsRequired();
            b.HasOne("UnitFlow360.Core.Entities.SupplierMaterialReturn", "SupplierMaterialReturn").WithMany("Lines")
                .HasForeignKey("SupplierMaterialReturnId").OnDelete(DeleteBehavior.Cascade).IsRequired()
                .HasConstraintName("FK_SupplierMaterialReturnLines_SupplierMaterialReturns_Supplier~");
            b.Navigation("SupplierMaterialReturn");
        });

modelBuilder.Entity("UnitFlow360.Core.Entities.SupplierMaterialReturnLine", b =>
        {
            b.Property<int>("Id").ValueGeneratedOnAdd().HasColumnType("INTEGER");
            b.Property<int>("GoodsReceiptLineId").HasColumnType("INTEGER");
            b.Property<int>("ItemId").HasColumnType("INTEGER");
            b.Property<string>("ItemCodeSnapshot").IsRequired().HasMaxLength(50).HasColumnType("TEXT");
            b.Property<string>("ItemNameSnapshot").IsRequired().HasMaxLength(200).HasColumnType("TEXT");
            b.Property<decimal>("Quantity").HasPrecision(18, 3).HasColumnType("TEXT");
            b.Property<string>("Reason").IsRequired().HasMaxLength(300).HasColumnType("TEXT");
            b.Property<int>("SupplierMaterialReturnId").HasColumnType("INTEGER");
            b.Property<string>("UnitOfMeasureSnapshot").IsRequired().HasMaxLength(20).HasColumnType("TEXT");
            b.HasKey("Id");
            b.HasIndex("GoodsReceiptLineId");
            b.HasIndex("ItemId");
            b.HasIndex("SupplierMaterialReturnId");
            b.ToTable("SupplierMaterialReturnLines");
        });

        modelBuilder.Entity("UnitFlow360.Core.Entities.SupplierMaterialReturn", b => b.Navigation("Lines"));

    }
}