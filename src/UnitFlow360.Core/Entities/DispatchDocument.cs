namespace UnitFlow360.Core.Entities;

public sealed class DispatchDocument
{
    public int Id { get; set; }
    public string DispatchNumber { get; set; } = string.Empty;
    public DateTime DispatchDate { get; set; } = DateTime.Today;
    public int PartyId { get; set; }
    public string PartyCodeSnapshot { get; set; } = string.Empty;
    public string PartyNameSnapshot { get; set; } = string.Empty;
    public string? TransporterName { get; set; }
    public string? VehicleNumber { get; set; }
    public string? LrNumber { get; set; }
    public string? Notes { get; set; }
    public string Status { get; set; } = "Posted";
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public ICollection<DispatchLine> Lines { get; set; } = new List<DispatchLine>();
}