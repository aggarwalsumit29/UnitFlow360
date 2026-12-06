namespace UnitFlow360.Core.Entities;
public sealed class PackingDocument
{
 public int Id { get; set; }
 public string PackingNumber { get; set; } = "";
 public int SalesOrderId { get; set; }
 public SalesOrder? SalesOrder { get; set; }
 public DateTime PackingDate { get; set; } = DateTime.Today;
 public int PackageCount { get; set; }
 public string? PackageDescription { get; set; }
 public string Status { get; set; } = "Packed";
 public string? Notes { get; set; }
 public ICollection<PackingLine> Lines { get; set; } = new List<PackingLine>();
}
public sealed class PackingLine
{
 public int Id { get; set; }
 public int PackingDocumentId { get; set; }
 public PackingDocument? PackingDocument { get; set; }
 public int SalesOrderLineId { get; set; }
 public int ItemId { get; set; }
 public decimal Quantity { get; set; }
}