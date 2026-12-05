namespace UnitFlow360.Core.Entities;

public sealed class SalesOrder
{
    public int Id { get; set; }
    public string OrderNumber { get; set; } = string.Empty;
    public int PartyId { get; set; }
    public Party? Party { get; set; }
    public string PartyCodeSnapshot { get; set; } = string.Empty;
    public string PartyNameSnapshot { get; set; } = string.Empty;
    public DateTime OrderDate { get; set; } = DateTime.Today;
    public DateTime? RequiredByDate { get; set; }
    public string Status { get; set; } = "Draft";
    public string? Notes { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAtUtc { get; set; }
    public DateTime? ConfirmedAtUtc { get; set; }
    public ICollection<SalesOrderLine> Lines { get; set; } = new List<SalesOrderLine>();
}