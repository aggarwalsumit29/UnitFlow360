namespace UnitFlow360.Core.Entities;

public sealed class DispatchStatusUpdate
{
    public int Id { get; set; }
    public int DispatchDocumentId { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
    public string? ReceivedBy { get; set; }
    public string? Notes { get; set; }
    public DispatchDocument? DispatchDocument { get; set; }
}
