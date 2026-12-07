namespace UnitFlow360.Core.Entities;

public sealed class PurchaseRequest
{
    public int Id { get; set; }
    public string RequestNumber { get; set; } = string.Empty;
    public DateTime RequestDate { get; set; } = DateTime.Today;
    public DateTime? RequiredByDate { get; set; }
    public string Status { get; set; } = "Draft";
    public string? Notes { get; set; }
    public string? PurchaseOrderNumber { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAtUtc { get; set; }
    public ICollection<PurchaseRequestLine> Lines { get; set; } = new List<PurchaseRequestLine>();
}