namespace UnitFlow360.Core.Entities;

public sealed class SupplierReturn
{
    public int Id { get; set; }
    public string ReturnNumber { get; set; } = string.Empty;
    public DateTime ReturnDate { get; set; } = DateTime.Today;
    public int SupplierId { get; set; }
    public string SupplierNameSnapshot { get; set; } = string.Empty;
    public int GoodsReceiptId { get; set; }
    public string GoodsReceiptNumberSnapshot { get; set; } = string.Empty;
    public string ReturnType { get; set; } = "Replacement";
    public string Status { get; set; } = "Issued";
    public string? Reference { get; set; }
    public string? Notes { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public ICollection<SupplierReturnLine> Lines { get; set; } = new List<SupplierReturnLine>();
}
