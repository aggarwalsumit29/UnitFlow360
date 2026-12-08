namespace UnitFlow360.Core.Entities;

public sealed class SupplierMaterialReturn
{
    public int Id { get; set; }
    public string ReturnNumber { get; set; } = string.Empty;
    public DateTime ReturnDate { get; set; } = DateTime.Today;
    public int SupplierId { get; set; }
    public string SupplierCodeSnapshot { get; set; } = string.Empty;
    public string SupplierNameSnapshot { get; set; } = string.Empty;
    public string Status { get; set; } = "Posted";
    public string ReplacementStatus { get; set; } = "Pending";
    public string? ReplacementPurchaseOrderNumber { get; set; }
    public string? SupplierReference { get; set; }
    public string? Notes { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public ICollection<SupplierMaterialReturnLine> Lines { get; set; } = new List<SupplierMaterialReturnLine>();
}