namespace UnitFlow360.Core.Entities;

public sealed class BillOfMaterial
{
    public int Id { get; set; }
    public int FinishedItemId { get; set; }
    public string FinishedItemCodeSnapshot { get; set; } = string.Empty;
    public string FinishedItemNameSnapshot { get; set; } = string.Empty;
    public string RevisionCode { get; set; } = "A";
    public string Status { get; set; } = "Draft";
    public DateTime EffectiveFrom { get; set; } = DateTime.Today;
    public DateTime? EffectiveTo { get; set; }
    public string? Notes { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public ICollection<BillOfMaterialLine> Lines { get; set; } = new List<BillOfMaterialLine>();
}