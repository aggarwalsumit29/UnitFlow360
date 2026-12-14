namespace UnitFlow360.Core.Entities;

public sealed class SupplierMaterialReturnLine
{
    public int Id { get; set; }
    public int SupplierMaterialReturnId { get; set; }
    public SupplierMaterialReturn? SupplierMaterialReturn { get; set; }
    public int GoodsReceiptLineId { get; set; }
    public int ItemId { get; set; }
    public string ItemCodeSnapshot { get; set; } = string.Empty;
    public string ItemNameSnapshot { get; set; } = string.Empty;
    public string UnitOfMeasureSnapshot { get; set; } = "Nos";
    public decimal Quantity { get; set; }
    public string Reason { get; set; } = string.Empty;
}