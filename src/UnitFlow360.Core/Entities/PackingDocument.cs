namespace UnitFlow360.Core.Entities;

public sealed class PackingDocument
{
    public int Id { get; set; }
    public string PackingNumber { get; set; } = string.Empty;
    public DateTime PackingDate { get; set; } = DateTime.Today;
    public int SalesOrderId { get; set; }
    public SalesOrder? SalesOrder { get; set; }
    public int PartyId { get; set; }
    public string PartyCodeSnapshot { get; set; } = string.Empty;
    public string PartyNameSnapshot { get; set; } = string.Empty;
    public string Status { get; set; } = "Posted";
    public string? Notes { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public ICollection<PackingLine> Lines { get; set; } = new List<PackingLine>();
}
