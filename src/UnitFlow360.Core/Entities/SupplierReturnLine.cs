namespace UnitFlow360.Core.Entities;

public sealed class SupplierReturnLine
{
    public int Id { get; set; }
    public int SupplierReturnId { get; set; }
    public SupplierReturn? SupplierReturn { get; set; }
    public int GoodsReceiptLineId { get; set; }
    public int ItemId { get; set; }
    public string ItemCodeSnapshot { get; set; } = string.Empty;
    public string ItemNameSnapshot { get; set; } = string.Empty;
    public string UnitOfMeasureSnapshot { get; set; } = "Nos";
    public decimal Quantity { get; set; }
    public decimal ReplacementReceivedQuantity { get; set; }
    public string? Reason { get; set; }
}
