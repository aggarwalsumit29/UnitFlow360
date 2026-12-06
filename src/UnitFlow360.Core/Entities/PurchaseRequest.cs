namespace UnitFlow360.Core.Entities;
public sealed class PurchaseRequest
{
 public int Id { get; set; }
 public string RequestNumber { get; set; } = "";
 public DateTime RequestDate { get; set; } = DateTime.Today;
 public string Status { get; set; } = "Open";
 public string? Notes { get; set; }
 public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
 public ICollection<PurchaseRequestLine> Lines { get; set; } = new List<PurchaseRequestLine>();
}
public sealed class PurchaseRequestLine
{
 public int Id { get; set; }
 public int PurchaseRequestId { get; set; }
 public PurchaseRequest? PurchaseRequest { get; set; }
 public int ItemId { get; set; }
 public string ItemCodeSnapshot { get; set; } = "";
 public string ItemNameSnapshot { get; set; } = "";
 public string UnitSnapshot { get; set; } = "Nos";
 public decimal Quantity { get; set; }
 public decimal OrderedQuantity { get; set; }
}