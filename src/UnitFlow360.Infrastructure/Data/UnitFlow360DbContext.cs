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
    public DbSet<PurchaseRequest> PurchaseRequests => Set<PurchaseRequest>();
    public DbSet<PurchaseRequestLine> PurchaseRequestLines => Set<PurchaseRequestLine>();
    public DbSet<SupplierQuotation> SupplierQuotations => Set<SupplierQuotation>();
    public DbSet<SupplierQuotationLine> SupplierQuotationLines => Set<SupplierQuotationLine>();
    public DbSet<PurchaseOrder> PurchaseOrders => Set<PurchaseOrder>();
    public DbSet<PurchaseOrderLine> PurchaseOrderLines => Set<PurchaseOrderLine>();
    public DbSet<GoodsReceipt> GoodsReceipts => Set<GoodsReceipt>();
    public DbSet<GoodsReceiptLine> GoodsReceiptLines => Set<GoodsReceiptLine>();
    public DbSet<PackingDocument> PackingDocuments => Set<PackingDocument>();
    public DbSet<PackingLine> PackingLines => Set<PackingLine>();
    public DbSet<CustomerReturn> CustomerReturns => Set<CustomerReturn>();
    public DbSet<CustomerReturnLine> CustomerReturnLines => Set<CustomerReturnLine>();
    public DbSet<AuditEntry> AuditEntries => Set<AuditEntry>();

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
            entity.HasOne<Supplier>().WithMany().HasForeignKey(x => x.PreferredSupplierId).OnDelete(DeleteBehavior.SetNull);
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
            entity.HasOne<Item>().WithMany().HasForeignKey(x => x.ItemId).OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(x => x.DispatchDocumentId);
            entity.HasIndex(x => x.SalesOrderLineId);
            entity.HasIndex(x => x.ItemId);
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

        modelBuilder.Entity<PurchaseRequest>(e =>
        {
            e.ToTable("PurchaseRequests"); e.HasKey(x => x.Id);
            e.Property(x => x.RequestNumber).HasMaxLength(30).IsRequired();
            e.Property(x => x.Status).HasMaxLength(20).IsRequired();
            e.Property(x => x.Notes).HasMaxLength(1000);
            e.HasIndex(x => x.RequestNumber).IsUnique();
            e.HasMany(x => x.Lines).WithOne(x => x.PurchaseRequest).HasForeignKey(x => x.PurchaseRequestId).OnDelete(DeleteBehavior.Cascade);
        });
        modelBuilder.Entity<PurchaseRequestLine>(e =>
        {
            e.ToTable("PurchaseRequestLines"); e.HasKey(x => x.Id);
            e.Property(x => x.ItemCodeSnapshot).HasMaxLength(50).IsRequired();
            e.Property(x => x.ItemNameSnapshot).HasMaxLength(200).IsRequired();
            e.Property(x => x.UnitSnapshot).HasMaxLength(20).IsRequired();
            e.Property(x => x.Quantity).HasPrecision(18,3); e.Property(x => x.OrderedQuantity).HasPrecision(18,3);
            e.HasOne<Item>().WithMany().HasForeignKey(x => x.ItemId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<SupplierQuotation>(e =>
        {
            e.ToTable("SupplierQuotations"); e.HasKey(x => x.Id);
            e.Property(x => x.QuotationNumber).HasMaxLength(30).IsRequired();
            e.Property(x => x.SupplierNameSnapshot).HasMaxLength(150).IsRequired();
            e.Property(x => x.Status).HasMaxLength(20).IsRequired();
            e.Property(x => x.Notes).HasMaxLength(1000);
            e.HasIndex(x => x.QuotationNumber).IsUnique();
            e.HasOne<PurchaseRequest>().WithMany().HasForeignKey(x => x.PurchaseRequestId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<Supplier>().WithMany().HasForeignKey(x => x.SupplierId).OnDelete(DeleteBehavior.Restrict);
            e.HasMany(x => x.Lines).WithOne(x => x.SupplierQuotation).HasForeignKey(x => x.SupplierQuotationId).OnDelete(DeleteBehavior.Cascade);
        });
        modelBuilder.Entity<SupplierQuotationLine>(e =>
        {
            e.ToTable("SupplierQuotationLines"); e.HasKey(x => x.Id);
            e.Property(x => x.Quantity).HasPrecision(18,3); e.Property(x => x.UnitPrice).HasPrecision(18,2);
            e.Property(x => x.TaxPercent).HasPrecision(5,2); e.Property(x => x.FreightPerUnit).HasPrecision(18,2);
            e.HasOne<Item>().WithMany().HasForeignKey(x => x.ItemId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<PurchaseOrder>(e =>
        {
            e.ToTable("PurchaseOrders"); e.HasKey(x => x.Id);
            e.Property(x => x.PurchaseOrderNumber).HasMaxLength(30).IsRequired();
            e.Property(x => x.SupplierCodeSnapshot).HasMaxLength(30).IsRequired();
            e.Property(x => x.SupplierNameSnapshot).HasMaxLength(150).IsRequired();
            e.Property(x => x.Status).HasMaxLength(20).IsRequired();
            e.Property(x => x.SupplierInvoiceReference).HasMaxLength(100);
            e.Property(x => x.Notes).HasMaxLength(1000);
            e.HasIndex(x => x.PurchaseOrderNumber).IsUnique();
            e.HasOne<Supplier>().WithMany().HasForeignKey(x => x.SupplierId).OnDelete(DeleteBehavior.Restrict);
            e.HasMany(x => x.Lines).WithOne(x => x.PurchaseOrder).HasForeignKey(x => x.PurchaseOrderId).OnDelete(DeleteBehavior.Cascade);
        });
        modelBuilder.Entity<PurchaseOrderLine>(e =>
        {
            e.ToTable("PurchaseOrderLines"); e.HasKey(x => x.Id);
            e.Property(x => x.ItemCodeSnapshot).HasMaxLength(50).IsRequired();
            e.Property(x => x.ItemNameSnapshot).HasMaxLength(200).IsRequired();
            e.Property(x => x.UnitSnapshot).HasMaxLength(20).IsRequired();
            e.Property(x => x.OrderedQuantity).HasPrecision(18,3); e.Property(x => x.ReceivedQuantity).HasPrecision(18,3);
            e.Property(x => x.RejectedQuantity).HasPrecision(18,3); e.Property(x => x.UnitPrice).HasPrecision(18,2);
            e.HasOne<Item>().WithMany().HasForeignKey(x => x.ItemId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<GoodsReceipt>(e =>
        {
            e.ToTable("GoodsReceipts"); e.HasKey(x => x.Id);
            e.Property(x => x.ReceiptNumber).HasMaxLength(30).IsRequired();
            e.Property(x => x.SupplierInvoiceNumber).HasMaxLength(100);
            e.Property(x => x.Status).HasMaxLength(20).IsRequired(); e.Property(x => x.Notes).HasMaxLength(1000);
            e.HasIndex(x => x.ReceiptNumber).IsUnique();
            e.HasOne<PurchaseOrder>().WithMany().HasForeignKey(x => x.PurchaseOrderId).OnDelete(DeleteBehavior.Restrict);
            e.HasMany(x => x.Lines).WithOne(x => x.GoodsReceipt).HasForeignKey(x => x.GoodsReceiptId).OnDelete(DeleteBehavior.Cascade);
        });
        modelBuilder.Entity<GoodsReceiptLine>(e =>
        {
            e.ToTable("GoodsReceiptLines"); e.HasKey(x => x.Id);
            e.Property(x => x.ReceivedQuantity).HasPrecision(18,3); e.Property(x => x.RejectedQuantity).HasPrecision(18,3);
            e.Property(x => x.Condition).HasMaxLength(30).IsRequired(); e.Property(x => x.InspectionNotes).HasMaxLength(500);
            e.HasOne<PurchaseOrderLine>().WithMany().HasForeignKey(x => x.PurchaseOrderLineId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<Item>().WithMany().HasForeignKey(x => x.ItemId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<PackingDocument>(e =>
        {
            e.ToTable("PackingDocuments"); e.HasKey(x => x.Id);
            e.Property(x => x.PackingNumber).HasMaxLength(30).IsRequired();
            e.Property(x => x.PackageDescription).HasMaxLength(500); e.Property(x => x.Status).HasMaxLength(20).IsRequired();
            e.Property(x => x.Notes).HasMaxLength(1000); e.HasIndex(x => x.PackingNumber).IsUnique();
            e.HasOne(x => x.SalesOrder).WithMany().HasForeignKey(x => x.SalesOrderId).OnDelete(DeleteBehavior.Restrict);
            e.HasMany(x => x.Lines).WithOne(x => x.PackingDocument).HasForeignKey(x => x.PackingDocumentId).OnDelete(DeleteBehavior.Cascade);
        });
        modelBuilder.Entity<PackingLine>(e =>
        {
            e.ToTable("PackingLines"); e.HasKey(x => x.Id); e.Property(x => x.Quantity).HasPrecision(18,3);
            e.HasOne<SalesOrderLine>().WithMany().HasForeignKey(x => x.SalesOrderLineId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<Item>().WithMany().HasForeignKey(x => x.ItemId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<CustomerReturn>(e =>
        {
            e.ToTable("CustomerReturns"); e.HasKey(x => x.Id);
            e.Property(x => x.ReturnNumber).HasMaxLength(30).IsRequired(); e.Property(x => x.Reason).HasMaxLength(300).IsRequired();
            e.Property(x => x.Status).HasMaxLength(20).IsRequired(); e.Property(x => x.Notes).HasMaxLength(1000);
            e.HasIndex(x => x.ReturnNumber).IsUnique();
            e.HasOne(x => x.DispatchDocument).WithMany().HasForeignKey(x => x.DispatchDocumentId).OnDelete(DeleteBehavior.Restrict);
            e.HasMany(x => x.Lines).WithOne(x => x.CustomerReturn).HasForeignKey(x => x.CustomerReturnId).OnDelete(DeleteBehavior.Cascade);
        });
        modelBuilder.Entity<CustomerReturnLine>(e =>
        {
            e.ToTable("CustomerReturnLines"); e.HasKey(x => x.Id); e.Property(x => x.Quantity).HasPrecision(18,3);
            e.Property(x => x.Disposition).HasMaxLength(20).IsRequired(); e.Property(x => x.InspectionNotes).HasMaxLength(500);
            e.HasOne<DispatchLine>().WithMany().HasForeignKey(x => x.DispatchLineId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<Item>().WithMany().HasForeignKey(x => x.ItemId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<AuditEntry>(e =>
        {
            e.ToTable("AuditEntries"); e.HasKey(x => x.Id);
            e.Property(x => x.Action).HasMaxLength(50).IsRequired(); e.Property(x => x.EntityType).HasMaxLength(80).IsRequired();
            e.Property(x => x.EntityKey).HasMaxLength(80).IsRequired(); e.Property(x => x.Details).HasMaxLength(2000);
            e.Property(x => x.UserName).HasMaxLength(100).IsRequired(); e.HasIndex(x => x.OccurredAtUtc);
        });
    }
}
