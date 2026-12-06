namespace UnitFlow360.Core.Entities;

public sealed class StockMovementLine
{
    public int Id { get; set; }
    public int StockMovementId { get; set; }
    public StockMovement? StockMovement { get; set; }
    public int ItemId { get; set; }
    public Item? Item { get; set; }
    public string ItemCodeSnapshot { get; set; } = string.Empty;
    public string ItemNameSnapshot { get; set; } = string.Empty;
    public string UnitOfMeasureSnapshot { get; set; } = "Nos";
    public decimal Quantity { get; set; }
}
