namespace UnitFlow360.Core.Entities;

public sealed class GoodsReceipt
{
    public int Id { get; set; }
    public string ReceiptNumber { get; set; } = string.Empty;
    public DateTime ReceiptDate { get; set; } = DateTime.Today;
    public int PurchaseOrderId { get; set; }
    public PurchaseOrder? PurchaseOrder { get; set; }
    public string PurchaseOrderNumberSnapshot { get; set; } = string.Empty;
    public int SupplierId { get; set; }
    public string SupplierNameSnapshot { get; set; } = string.Empty;
    public string? SupplierChallanNumber { get; set; }
    public string Status { get; set; } = "Posted";
    public string? Notes { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public ICollection<GoodsReceiptLine> Lines { get; set; } = new List<GoodsReceiptLine>();
}