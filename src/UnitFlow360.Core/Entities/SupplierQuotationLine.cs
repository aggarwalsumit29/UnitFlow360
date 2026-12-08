namespace UnitFlow360.Core.Entities;

public sealed class SupplierQuotationLine
{
    public int Id { get; set; }
    public int SupplierQuotationId { get; set; }
    public SupplierQuotation? SupplierQuotation { get; set; }
    public int PurchaseRequestLineId { get; set; }
    public int ItemId { get; set; }
    public string ItemCodeSnapshot { get; set; } = string.Empty;
    public string ItemNameSnapshot { get; set; } = string.Empty;
    public string UnitOfMeasureSnapshot { get; set; } = "Nos";
    public decimal QuotedQuantity { get; set; }
    public decimal UnitRate { get; set; }
    public decimal TaxPercent { get; set; }
}