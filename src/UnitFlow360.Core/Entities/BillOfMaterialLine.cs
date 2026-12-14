namespace UnitFlow360.Core.Entities;

public sealed class BillOfMaterialLine
{
    public int Id { get; set; }
    public int BillOfMaterialId { get; set; }
    public BillOfMaterial? BillOfMaterial { get; set; }
    public int ComponentItemId { get; set; }
    public string ComponentItemCodeSnapshot { get; set; } = string.Empty;
    public string ComponentItemNameSnapshot { get; set; } = string.Empty;
    public string UnitOfMeasureSnapshot { get; set; } = "Nos";
    public decimal QuantityPer { get; set; }
    public decimal ScrapPercent { get; set; }
    public string? Notes { get; set; }
}