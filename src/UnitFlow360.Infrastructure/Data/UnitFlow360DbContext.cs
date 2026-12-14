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
    public DbSet<SalesOrder> SalesOrders => Set<SalesOrder>();
    public DbSet<SalesOrderLine> SalesOrderLines => Set<SalesOrderLine>();
    public DbSet<StockMovement> StockMovements => Set<StockMovement>();
    public DbSet<StockMovementLine> StockMovementLines => Set<StockMovementLine>();
    public DbSet<DispatchDocument> DispatchDocuments => Set<DispatchDocument>();
    public DbSet<DispatchLine> DispatchLines => Set<DispatchLine>();
    public DbSet<DispatchStatusUpdate> DispatchStatusUpdates => Set<DispatchStatusUpdate>();
    public DbSet<PackingDocument> PackingDocuments => Set<PackingDocument>();
    public DbSet<PackingLine> PackingLines => Set<PackingLine>();
    public DbSet<PurchaseRequest> PurchaseRequests => Set<PurchaseRequest>();
    public DbSet<PurchaseRequestLine> PurchaseRequestLines => Set<PurchaseRequestLine>();
    public DbSet<PurchaseOrder> PurchaseOrders => Set<PurchaseOrder>();
    public DbSet<PurchaseOrderLine> PurchaseOrderLines => Set<PurchaseOrderLine>();
    public DbSet<GoodsReceipt> GoodsReceipts => Set<GoodsReceipt>();
    public DbSet<GoodsReceiptLine> GoodsReceiptLines => Set<GoodsReceiptLine>();
    public DbSet<SupplierMaterialReturn> SupplierMaterialReturns => Set<SupplierMaterialReturn>();
    public DbSet<SupplierMaterialReturnLine> SupplierMaterialReturnLines => Set<SupplierMaterialReturnLine>();
    public DbSet<BillOfMaterial> BillOfMaterials => Set<BillOfMaterial>();
    public DbSet<BillOfMaterialLine> BillOfMaterialLines => Set<BillOfMaterialLine>();
    public DbSet<ProductionOrder> ProductionOrders => Set<ProductionOrder>();
    public DbSet<ProductionExecutionDocument> ProductionExecutionDocuments => Set<ProductionExecutionDocument>();
    public DbSet<ProductionExecutionLine> ProductionExecutionLines => Set<ProductionExecutionLine>();
    public DbSet<PriceListEntry> PriceListEntries => Set<PriceListEntry>();
    public DbSet<SupplierQuotation> SupplierQuotations => Set<SupplierQuotation>();
    public DbSet<SupplierQuotationLine> SupplierQuotationLines => Set<SupplierQuotationLine>();
    public DbSet<PartyMaterialReturn> PartyMaterialReturns => Set<PartyMaterialReturn>();
    public DbSet<PartyMaterialReturnLine> PartyMaterialReturnLines => Set<PartyMaterialReturnLine>();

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

        modelBuilder.Entity<SalesOrder>(entity =>
        {
            entity.ToTable("SalesOrders");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.OrderNumber).HasMaxLength(30).IsRequired();
            entity.Property(x => x.PartyCodeSnapshot).HasMaxLength(30).IsRequired();
            entity.Property(x => x.PartyNameSnapshot).HasMaxLength(150).IsRequired();
            entity.Property(x => x.Status).HasMaxLength(30).IsRequired();
            entity.Property(x => x.Notes).HasMaxLength(1000);
            entity.HasIndex(x => x.OrderNumber).IsUnique();
            entity.HasIndex(x => new { x.PartyId, x.OrderDate });
            entity.HasOne(x => x.Party).WithMany()
                .HasForeignKey(x => x.PartyId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<SalesOrderLine>(entity =>
        {
            entity.ToTable("SalesOrderLines");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.ItemCodeSnapshot).HasMaxLength(50).IsRequired();
            entity.Property(x => x.ItemNameSnapshot).HasMaxLength(200).IsRequired();
            entity.Property(x => x.UnitOfMeasureSnapshot).HasMaxLength(20).IsRequired();
            entity.Property(x => x.Quantity).HasPrecision(18, 3);
            entity.Property(x => x.UnitPrice).HasPrecision(18, 2);
            entity.Property(x => x.DiscountPercent).HasPrecision(5, 2);
            entity.HasOne(x => x.SalesOrder).WithMany(x => x.Lines)
                .HasForeignKey(x => x.SalesOrderId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(x => x.Item).WithMany()
                .HasForeignKey(x => x.ItemId).OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(x => x.SalesOrderId);
        });

        modelBuilder.Entity<StockMovement>(entity =>
        {
            entity.ToTable("StockMovements");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.DocumentNumber).HasMaxLength(30).IsRequired();
            entity.Property(x => x.MovementType).HasMaxLength(20).IsRequired();
            entity.Property(x => x.Reference).HasMaxLength(100);
            entity.Property(x => x.Notes).HasMaxLength(1000);
            entity.HasIndex(x => x.DocumentNumber).IsUnique();
            entity.HasIndex(x => x.MovementDate);
        });

        modelBuilder.Entity<DispatchDocument>(entity =>
        {
            entity.ToTable("DispatchDocuments");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.DispatchNumber).HasMaxLength(30).IsRequired();
            entity.Property(x => x.PartyCodeSnapshot).HasMaxLength(30).IsRequired();
            entity.Property(x => x.PartyNameSnapshot).HasMaxLength(150).IsRequired();
            entity.Property(x => x.TransporterName).HasMaxLength(150);
            entity.Property(x => x.VehicleNumber).HasMaxLength(30);
            entity.Property(x => x.LrNumber).HasMaxLength(50);
            entity.Property(x => x.Notes).HasMaxLength(1000);
            entity.Property(x => x.Status).HasMaxLength(20).IsRequired();
            entity.HasIndex(x => x.DispatchNumber).IsUnique();
            entity.HasIndex(x => new { x.PartyId, x.DispatchDate });
            entity.HasOne<Party>().WithMany().HasForeignKey(x => x.PartyId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<DispatchStatusUpdate>(entity =>
        {
            entity.ToTable("DispatchStatusUpdates");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Status).HasMaxLength(30).IsRequired();
            entity.Property(x => x.ReceivedBy).HasMaxLength(150);
            entity.Property(x => x.Notes).HasMaxLength(500);
            entity.HasIndex(x => new { x.DispatchDocumentId, x.UpdatedAtUtc });
            entity.HasOne(x => x.DispatchDocument).WithMany()
                .HasForeignKey(x => x.DispatchDocumentId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<DispatchLine>(entity =>
        {
            entity.ToTable("DispatchLines");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.ItemCodeSnapshot).HasMaxLength(50).IsRequired();
            entity.Property(x => x.ItemNameSnapshot).HasMaxLength(200).IsRequired();
            entity.Property(x => x.UnitOfMeasureSnapshot).HasMaxLength(20).IsRequired();
            entity.Property(x => x.Quantity).HasPrecision(18, 3);
            entity.HasOne(x => x.DispatchDocument).WithMany(x => x.Lines)
                .HasForeignKey(x => x.DispatchDocumentId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(x => x.SalesOrderLine).WithMany()
                .HasForeignKey(x => x.SalesOrderLineId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.PackingLine).WithMany()
                .HasForeignKey(x => x.PackingLineId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<Item>().WithMany().HasForeignKey(x => x.ItemId).OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(x => x.DispatchDocumentId);
            entity.HasIndex(x => x.SalesOrderLineId);
            entity.HasIndex(x => x.PackingLineId);
            entity.HasIndex(x => x.ItemId);
        });

        modelBuilder.Entity<PackingDocument>(entity =>
        {
            entity.ToTable("PackingDocuments");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.PackingNumber).HasMaxLength(30).IsRequired();
            entity.Property(x => x.PartyCodeSnapshot).HasMaxLength(30).IsRequired();
            entity.Property(x => x.PartyNameSnapshot).HasMaxLength(150).IsRequired();
            entity.Property(x => x.Status).HasMaxLength(20).IsRequired();
            entity.Property(x => x.Notes).HasMaxLength(1000);
            entity.HasIndex(x => x.PackingNumber).IsUnique();
            entity.HasIndex(x => new { x.SalesOrderId, x.PackingDate });
            entity.HasOne(x => x.SalesOrder).WithMany().HasForeignKey(x => x.SalesOrderId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<Party>().WithMany().HasForeignKey(x => x.PartyId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<PackingLine>(entity =>
        {
            entity.ToTable("PackingLines");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.ItemCodeSnapshot).HasMaxLength(50).IsRequired();
            entity.Property(x => x.ItemNameSnapshot).HasMaxLength(200).IsRequired();
            entity.Property(x => x.UnitOfMeasureSnapshot).HasMaxLength(20).IsRequired();
            entity.Property(x => x.Quantity).HasPrecision(18, 3);
            entity.HasOne(x => x.PackingDocument).WithMany(x => x.Lines).HasForeignKey(x => x.PackingDocumentId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(x => x.SalesOrderLine).WithMany().HasForeignKey(x => x.SalesOrderLineId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<Item>().WithMany().HasForeignKey(x => x.ItemId).OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(x => x.PackingDocumentId);
            entity.HasIndex(x => x.SalesOrderLineId);
            entity.HasIndex(x => x.ItemId);
        });

        modelBuilder.Entity<PurchaseRequest>(entity =>
        {
            entity.ToTable("PurchaseRequests");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.RequestNumber).HasMaxLength(30).IsRequired();
            entity.Property(x => x.Status).HasMaxLength(20).IsRequired();
            entity.Property(x => x.Notes).HasMaxLength(1000);
            entity.Property(x => x.PurchaseOrderNumber).HasMaxLength(30);
            entity.HasIndex(x => x.RequestNumber).IsUnique();
            entity.HasIndex(x => new { x.Status, x.RequestDate });
        });
        modelBuilder.Entity<PurchaseRequestLine>(entity =>
        {
            entity.ToTable("PurchaseRequestLines");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.ItemCodeSnapshot).HasMaxLength(50).IsRequired();
            entity.Property(x => x.ItemNameSnapshot).HasMaxLength(200).IsRequired();
            entity.Property(x => x.UnitOfMeasureSnapshot).HasMaxLength(20).IsRequired();
            entity.Property(x => x.RequestedQuantity).HasPrecision(18, 3);
            entity.Property(x => x.Purpose).HasMaxLength(300);
            entity.HasOne(x => x.PurchaseRequest).WithMany(x => x.Lines)
                .HasForeignKey(x => x.PurchaseRequestId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne<Item>().WithMany().HasForeignKey(x => x.ItemId).OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(x => x.PurchaseRequestId);
        });

        modelBuilder.Entity<PurchaseOrder>(entity =>
        {
            entity.ToTable("PurchaseOrders");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.OrderNumber).HasMaxLength(30).IsRequired();
            entity.Property(x => x.SupplierCodeSnapshot).HasMaxLength(30).IsRequired();
            entity.Property(x => x.SupplierNameSnapshot).HasMaxLength(150).IsRequired();
            entity.Property(x => x.Status).HasMaxLength(20).IsRequired();
            entity.Property(x => x.SupplierReference).HasMaxLength(100);
            entity.Property(x => x.Notes).HasMaxLength(1000);
            entity.HasIndex(x => x.OrderNumber).IsUnique();
            entity.HasIndex(x => new { x.SupplierId, x.OrderDate });
            entity.HasOne<Supplier>().WithMany().HasForeignKey(x => x.SupplierId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<PurchaseOrderLine>(entity =>
        {
            entity.ToTable("PurchaseOrderLines");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.ItemCodeSnapshot).HasMaxLength(50).IsRequired();
            entity.Property(x => x.ItemNameSnapshot).HasMaxLength(200).IsRequired();
            entity.Property(x => x.UnitOfMeasureSnapshot).HasMaxLength(20).IsRequired();
            entity.Property(x => x.OrderedQuantity).HasPrecision(18, 3);
            entity.Property(x => x.UnitCost).HasPrecision(18, 2);
            entity.HasOne(x => x.PurchaseOrder).WithMany(x => x.Lines).HasForeignKey(x => x.PurchaseOrderId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne<Item>().WithMany().HasForeignKey(x => x.ItemId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<GoodsReceipt>(entity =>
        {
            entity.ToTable("GoodsReceipts");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.ReceiptNumber).HasMaxLength(30).IsRequired();
            entity.Property(x => x.PurchaseOrderNumberSnapshot).HasMaxLength(30).IsRequired();
            entity.Property(x => x.SupplierNameSnapshot).HasMaxLength(150).IsRequired();
            entity.Property(x => x.SupplierChallanNumber).HasMaxLength(100);
            entity.Property(x => x.Status).HasMaxLength(20).IsRequired();
            entity.Property(x => x.Notes).HasMaxLength(1000);
            entity.HasIndex(x => x.ReceiptNumber).IsUnique();
            entity.HasOne(x => x.PurchaseOrder).WithMany().HasForeignKey(x => x.PurchaseOrderId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<Supplier>().WithMany().HasForeignKey(x => x.SupplierId).OnDelete(DeleteBehavior.Restrict);
        });
modelBuilder.Entity<SupplierReturnLine>(entity =>
        {
            entity.ToTable("SupplierReturnLines");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.ItemCodeSnapshot).HasMaxLength(50).IsRequired();
            entity.Property(x => x.ItemNameSnapshot).HasMaxLength(200).IsRequired();
            entity.Property(x => x.UnitOfMeasureSnapshot).HasMaxLength(20).IsRequired();
            entity.Property(x => x.Quantity).HasPrecision(18, 3);
            entity.Property(x => x.ReplacementReceivedQuantity).HasPrecision(18, 3);
            entity.Property(x => x.Reason).HasMaxLength(500);
            entity.HasOne(x => x.SupplierReturn).WithMany(x => x.Lines)
                .HasForeignKey(x => x.SupplierReturnId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne<GoodsReceiptLine>().WithMany().HasForeignKey(x => x.GoodsReceiptLineId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<Item>().WithMany().HasForeignKey(x => x.ItemId).OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(x => x.GoodsReceiptLineId);
        });

        modelBuilder.Entity<GoodsReceiptLine>(entity =>
        {
            entity.ToTable("GoodsReceiptLines");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.ItemCodeSnapshot).HasMaxLength(50).IsRequired();
            entity.Property(x => x.ItemNameSnapshot).HasMaxLength(200).IsRequired();
            entity.Property(x => x.UnitOfMeasureSnapshot).HasMaxLength(20).IsRequired();
            entity.Property(x => x.AcceptedQuantity).HasPrecision(18, 3);
            entity.Property(x => x.RejectedQuantity).HasPrecision(18, 3);
            entity.Property(x => x.RejectionReason).HasMaxLength(500);
            entity.HasOne(x => x.GoodsReceipt).WithMany(x => x.Lines).HasForeignKey(x => x.GoodsReceiptId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne<PurchaseOrderLine>().WithMany().HasForeignKey(x => x.PurchaseOrderLineId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<Item>().WithMany().HasForeignKey(x => x.ItemId).OnDelete(DeleteBehavior.Restrict);
        });


        modelBuilder.Entity<SupplierQuotation>(entity =>
        {
            entity.ToTable("SupplierQuotations");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.QuotationNumber).HasMaxLength(30).IsRequired();
            entity.Property(x => x.SupplierCodeSnapshot).HasMaxLength(30).IsRequired();
            entity.Property(x => x.SupplierNameSnapshot).HasMaxLength(150).IsRequired();
            entity.Property(x => x.Status).HasMaxLength(20).IsRequired();
            entity.Property(x => x.PaymentTerms).HasMaxLength(100);
            entity.Property(x => x.Notes).HasMaxLength(1000);
            entity.Property(x => x.FreightCharges).HasPrecision(18, 2);
            entity.Property(x => x.OtherCharges).HasPrecision(18, 2);
            entity.HasIndex(x => x.QuotationNumber).IsUnique();
            entity.HasIndex(x => new { x.PurchaseRequestId, x.SupplierId });
            entity.HasOne(x => x.PurchaseRequest).WithMany().HasForeignKey(x => x.PurchaseRequestId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<Supplier>().WithMany().HasForeignKey(x => x.SupplierId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<SupplierQuotationLine>(entity =>
        {
            entity.ToTable("SupplierQuotationLines");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.ItemCodeSnapshot).HasMaxLength(50).IsRequired();
            entity.Property(x => x.ItemNameSnapshot).HasMaxLength(200).IsRequired();
            entity.Property(x => x.UnitOfMeasureSnapshot).HasMaxLength(20).IsRequired();
            entity.Property(x => x.QuotedQuantity).HasPrecision(18, 3);
            entity.Property(x => x.UnitRate).HasPrecision(18, 2);
            entity.Property(x => x.TaxPercent).HasPrecision(5, 2);
            entity.HasOne(x => x.SupplierQuotation).WithMany(x => x.Lines).HasForeignKey(x => x.SupplierQuotationId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne<PurchaseRequestLine>().WithMany().HasForeignKey(x => x.PurchaseRequestLineId).OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("FK_SupplierQuotationLines_PurchaseRequestLines_PurchaseRequestLineId");
            entity.HasOne<Item>().WithMany().HasForeignKey(x => x.ItemId).OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(x => x.SupplierQuotationId);
        });
        modelBuilder.Entity<PartyMaterialReturn>(entity =>
        {
            entity.ToTable("PartyMaterialReturns");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.ReturnNumber).HasMaxLength(30).IsRequired();
            entity.Property(x => x.PartyCodeSnapshot).HasMaxLength(30).IsRequired();
            entity.Property(x => x.PartyNameSnapshot).HasMaxLength(150).IsRequired();
            entity.Property(x => x.Reference).HasMaxLength(100);
            entity.Property(x => x.Notes).HasMaxLength(1000);
            entity.HasIndex(x => x.ReturnNumber).IsUnique();
            entity.HasIndex(x => new { x.PartyId, x.ReturnDate });
            entity.HasOne<Party>().WithMany().HasForeignKey(x => x.PartyId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<PartyMaterialReturnLine>(entity =>
        {
            entity.ToTable("PartyMaterialReturnLines");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.ItemCodeSnapshot).HasMaxLength(50).IsRequired();
            entity.Property(x => x.ItemNameSnapshot).HasMaxLength(200).IsRequired();
            entity.Property(x => x.UnitOfMeasureSnapshot).HasMaxLength(20).IsRequired();
            entity.Property(x => x.Quantity).HasPrecision(18, 3);
            entity.Property(x => x.Disposition).HasMaxLength(20).IsRequired();
            entity.HasOne(x => x.PartyMaterialReturn).WithMany(x => x.Lines).HasForeignKey(x => x.PartyMaterialReturnId).OnDelete(DeleteBehavior.Cascade)
                .HasConstraintName("FK_PartyMaterialReturnLines_PartyMaterialReturns_PartyMaterialReturnId");
            entity.HasOne<DispatchLine>().WithMany().HasForeignKey(x => x.DispatchLineId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<Item>().WithMany().HasForeignKey(x => x.ItemId).OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(x => x.DispatchLineId);
        });

        modelBuilder.Entity<BillOfMaterial>(entity =>
        {
            entity.ToTable("BillOfMaterials");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.FinishedItemCodeSnapshot).HasMaxLength(50).IsRequired();
            entity.Property(x => x.FinishedItemNameSnapshot).HasMaxLength(200).IsRequired();
            entity.Property(x => x.RevisionCode).HasMaxLength(20).IsRequired();
            entity.Property(x => x.Status).HasMaxLength(20).IsRequired();
            entity.Property(x => x.Notes).HasMaxLength(1000);
            entity.HasIndex(x => new { x.FinishedItemId, x.RevisionCode }).IsUnique();
            entity.HasIndex(x => new { x.FinishedItemId, x.Status });
            entity.HasOne<Item>().WithMany().HasForeignKey(x => x.FinishedItemId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<BillOfMaterialLine>(entity =>
        {
            entity.ToTable("BillOfMaterialLines");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.ComponentItemCodeSnapshot).HasMaxLength(50).IsRequired();
            entity.Property(x => x.ComponentItemNameSnapshot).HasMaxLength(200).IsRequired();
            entity.Property(x => x.UnitOfMeasureSnapshot).HasMaxLength(20).IsRequired();
            entity.Property(x => x.QuantityPer).HasPrecision(18, 3);
            entity.Property(x => x.ScrapPercent).HasPrecision(5, 2);
            entity.Property(x => x.Notes).HasMaxLength(500);
            entity.HasOne(x => x.BillOfMaterial).WithMany(x => x.Lines)
                .HasForeignKey(x => x.BillOfMaterialId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne<Item>().WithMany().HasForeignKey(x => x.ComponentItemId).OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(x => x.BillOfMaterialId);
            entity.HasIndex(x => x.ComponentItemId);
        });
        modelBuilder.Entity<ProductionOrder>(entity =>
        {
            entity.ToTable("ProductionOrders");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.OrderNumber).HasMaxLength(30).IsRequired();
            entity.Property(x => x.FinishedItemCodeSnapshot).HasMaxLength(50).IsRequired();
            entity.Property(x => x.FinishedItemNameSnapshot).HasMaxLength(200).IsRequired();
            entity.Property(x => x.BomRevisionSnapshot).HasMaxLength(20).IsRequired();
            entity.Property(x => x.PlannedQuantity).HasPrecision(18, 3);
            entity.Property(x => x.Status).HasMaxLength(20).IsRequired();
            entity.Property(x => x.Notes).HasMaxLength(1000);
            entity.HasIndex(x => x.OrderNumber).IsUnique();
            entity.HasIndex(x => x.FinishedItemId);
            entity.HasIndex(x => x.BillOfMaterialId);
            entity.HasIndex(x => new { x.Status, x.PlannedStartDate });
            entity.HasOne<Item>().WithMany().HasForeignKey(x => x.FinishedItemId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<BillOfMaterial>().WithMany().HasForeignKey(x => x.BillOfMaterialId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<ProductionExecutionDocument>(entity =>
        {
            entity.ToTable("ProductionExecutionDocuments");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.DocumentNumber).HasMaxLength(30).IsRequired();
            entity.Property(x => x.DocumentType).HasMaxLength(30).IsRequired();
            entity.Property(x => x.Notes).HasMaxLength(1000);
            entity.HasIndex(x => x.DocumentNumber).IsUnique();
            entity.HasIndex(x => new { x.ProductionOrderId, x.DocumentDate });
            entity.HasIndex(x => x.StockMovementId).IsUnique();
            entity.HasOne(x => x.ProductionOrder).WithMany().HasForeignKey(x => x.ProductionOrderId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<StockMovement>().WithMany().HasForeignKey(x => x.StockMovementId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<ProductionExecutionLine>(entity =>
        {
            entity.ToTable("ProductionExecutionLines");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.ItemCodeSnapshot).HasMaxLength(50).IsRequired();
            entity.Property(x => x.ItemNameSnapshot).HasMaxLength(200).IsRequired();
            entity.Property(x => x.UnitOfMeasureSnapshot).HasMaxLength(20).IsRequired();
            entity.Property(x => x.Quantity).HasPrecision(18, 3);
            entity.HasOne(x => x.ProductionExecutionDocument).WithMany(x => x.Lines)
                .HasForeignKey(x => x.ProductionExecutionDocumentId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne<Item>().WithMany().HasForeignKey(x => x.ItemId).OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(x => x.ProductionExecutionDocumentId);
            entity.HasIndex(x => x.ItemId);
        });

modelBuilder.Entity<SupplierMaterialReturn>(entity =>
        {
            entity.ToTable("SupplierMaterialReturns");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.ReturnNumber).HasMaxLength(30).IsRequired();
            entity.Property(x => x.SupplierCodeSnapshot).HasMaxLength(30).IsRequired();
            entity.Property(x => x.SupplierNameSnapshot).HasMaxLength(150).IsRequired();
            entity.Property(x => x.Status).HasMaxLength(20).IsRequired();
            entity.Property(x => x.ReplacementStatus).HasMaxLength(20).IsRequired();
            entity.Property(x => x.ReplacementPurchaseOrderNumber).HasMaxLength(30);
            entity.Property(x => x.SupplierReference).HasMaxLength(100);
            entity.Property(x => x.Notes).HasMaxLength(1000);
            entity.HasIndex(x => x.ReturnNumber).IsUnique();
            entity.HasOne<Supplier>().WithMany().HasForeignKey(x => x.SupplierId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<SupplierMaterialReturnLine>(entity =>
        {
            entity.ToTable("SupplierMaterialReturnLines");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.ItemCodeSnapshot).HasMaxLength(50).IsRequired();
            entity.Property(x => x.ItemNameSnapshot).HasMaxLength(200).IsRequired();
            entity.Property(x => x.UnitOfMeasureSnapshot).HasMaxLength(20).IsRequired();
            entity.Property(x => x.Quantity).HasPrecision(18, 3);
            entity.Property(x => x.Reason).HasMaxLength(300).IsRequired();
            entity.HasOne(x => x.SupplierMaterialReturn).WithMany(x => x.Lines)
                .HasForeignKey(x => x.SupplierMaterialReturnId).OnDelete(DeleteBehavior.Cascade)
                .HasConstraintName("FK_SupplierMaterialReturnLines_SupplierMaterialReturns_Supplier~");
            entity.HasOne<GoodsReceiptLine>().WithMany().HasForeignKey(x => x.GoodsReceiptLineId).OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("FK_SupplierMaterialReturnLines_GoodsReceiptLines_GoodsReceiptLi~");
            entity.HasOne<Item>().WithMany().HasForeignKey(x => x.ItemId).OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(x => x.GoodsReceiptLineId);
        });

        modelBuilder.Entity<PriceListEntry>(entity =>
        {
            entity.ToTable("PriceListEntries");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.PriceListName).UseCollation("NOCASE").HasMaxLength(100).IsRequired();
            entity.Property(x => x.UnitPrice).HasPrecision(18, 2);
            entity.HasIndex(x => new { x.PriceListName, x.ItemId }).IsUnique();
            entity.HasOne<Item>().WithMany().HasForeignKey(x => x.ItemId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<StockMovementLine>(entity =>
        {
            entity.ToTable("StockMovementLines");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.ItemCodeSnapshot).HasMaxLength(50).IsRequired();
            entity.Property(x => x.ItemNameSnapshot).HasMaxLength(200).IsRequired();
            entity.Property(x => x.UnitOfMeasureSnapshot).HasMaxLength(20).IsRequired();
            entity.Property(x => x.Quantity).HasPrecision(18, 3);
            entity.HasOne(x => x.StockMovement).WithMany(x => x.Lines)
                .HasForeignKey(x => x.StockMovementId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(x => x.Item).WithMany()
                .HasForeignKey(x => x.ItemId).OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(x => x.StockMovementId);
            entity.HasIndex(x => x.ItemId);
        });
    }
}