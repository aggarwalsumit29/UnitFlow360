namespace UnitFlow360.Core.Entities;

public sealed class ProductionOrder
{
    public int Id { get; set; }
    public string OrderNumber { get; set; } = string.Empty;
    public int FinishedItemId { get; set; }
    public int BillOfMaterialId { get; set; }
    public string FinishedItemCodeSnapshot { get; set; } = string.Empty;
    public string FinishedItemNameSnapshot { get; set; } = string.Empty;
    public string BomRevisionSnapshot { get; set; } = string.Empty;
    public decimal PlannedQuantity { get; set; }
    public DateTime PlannedStartDate { get; set; } = DateTime.Today;
    public DateTime? RequiredByDate { get; set; }
    public string Status { get; set; } = "Draft";
    public string? Notes { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAtUtc { get; set; }
}