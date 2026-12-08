namespace UnitFlow360.Core.Entities;

public sealed class PartyMaterialReturn
{
    public int Id { get; set; }
    public string ReturnNumber { get; set; } = string.Empty;
    public DateTime ReturnDate { get; set; } = DateTime.Today;
    public int PartyId { get; set; }
    public string PartyCodeSnapshot { get; set; } = string.Empty;
    public string PartyNameSnapshot { get; set; } = string.Empty;
    public string? Reference { get; set; }
    public string? Notes { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public ICollection<PartyMaterialReturnLine> Lines { get; set; } = new List<PartyMaterialReturnLine>();
}