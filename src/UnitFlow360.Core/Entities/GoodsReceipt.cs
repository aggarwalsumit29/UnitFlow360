namespace UnitFlow360.Core.Entities;
public sealed class GoodsReceipt
{
 public int Id { get; set; }
 public string ReceiptNumber { get; set; } = "";
 public int PurchaseOrderId { get; set; }
 public DateTime ReceiptDate { get; set; } = DateTime.Today;
 public string? SupplierInvoiceNumber { get; set; }
 public DateTime? SupplierInvoiceDate { get; set; }
 public string Status { get; set; } = "Posted";
 public string? Notes { get; set; }
 public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
 public ICollection<GoodsReceiptLine> Lines { get; set; } = new List<GoodsReceiptLine>();
}
public sealed class GoodsReceiptLine
{
 public int Id { get; set; }
 public int GoodsReceiptId { get; set; }
 public GoodsReceipt? GoodsReceipt { get; set; }
 public int PurchaseOrderLineId { get; set; }
 public int ItemId { get; set; }
 public decimal ReceivedQuantity { get; set; }
 public decimal RejectedQuantity { get; set; }
 public string Condition { get; set; } = "Good";
 public string? InspectionNotes { get; set; }
}