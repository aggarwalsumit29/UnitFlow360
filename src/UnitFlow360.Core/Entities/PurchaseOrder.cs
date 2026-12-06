namespace UnitFlow360.Core.Entities;
public sealed class PurchaseOrder
{
 public int Id { get; set; }
 public string PurchaseOrderNumber { get; set; } = "";
 public int SupplierId { get; set; }
 public string SupplierCodeSnapshot { get; set; } = "";
 public string SupplierNameSnapshot { get; set; } = "";
 public DateTime OrderDate { get; set; } = DateTime.Today;
 public DateTime? ExpectedDate { get; set; }
 public string Status { get; set; } = "Open";
 public string? SupplierInvoiceReference { get; set; }
 public string? Notes { get; set; }
 public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
 public ICollection<PurchaseOrderLine> Lines { get; set; } = new List<PurchaseOrderLine>();
}
public sealed class PurchaseOrderLine
{
 public int Id { get; set; }
 public int PurchaseOrderId { get; set; }
 public PurchaseOrder? PurchaseOrder { get; set; }
 public int ItemId { get; set; }
 public string ItemCodeSnapshot { get; set; } = "";
 public string ItemNameSnapshot { get; set; } = "";
 public string UnitSnapshot { get; set; } = "Nos";
 public decimal OrderedQuantity { get; set; }
 public decimal ReceivedQuantity { get; set; }
 public decimal RejectedQuantity { get; set; }
 public decimal UnitPrice { get; set; }
}