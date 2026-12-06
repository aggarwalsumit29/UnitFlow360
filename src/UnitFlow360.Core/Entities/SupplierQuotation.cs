namespace UnitFlow360.Core.Entities;
public sealed class SupplierQuotation
{
 public int Id { get; set; }
 public string QuotationNumber { get; set; } = "";
 public int PurchaseRequestId { get; set; }
 public int SupplierId { get; set; }
 public string SupplierNameSnapshot { get; set; } = "";
 public DateTime QuotationDate { get; set; } = DateTime.Today;
 public DateTime? ValidUntil { get; set; }
 public string Status { get; set; } = "Received";
 public string? Notes { get; set; }
 public ICollection<SupplierQuotationLine> Lines { get; set; } = new List<SupplierQuotationLine>();
}
public sealed class SupplierQuotationLine
{
 public int Id { get; set; }
 public int SupplierQuotationId { get; set; }
 public SupplierQuotation? SupplierQuotation { get; set; }
 public int ItemId { get; set; }
 public decimal Quantity { get; set; }
 public decimal UnitPrice { get; set; }
 public decimal TaxPercent { get; set; }
 public decimal FreightPerUnit { get; set; }
}