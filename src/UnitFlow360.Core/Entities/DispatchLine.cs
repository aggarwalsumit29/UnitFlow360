namespace UnitFlow360.Core.Entities;

public sealed class DispatchLine
{
    public int Id { get; set; }
    public int DispatchDocumentId { get; set; }
    public DispatchDocument? DispatchDocument { get; set; }
    public int SalesOrderLineId { get; set; }
    public int? PackingLineId { get; set; }
    public PackingLine? PackingLine { get; set; }
    public SalesOrderLine? SalesOrderLine { get; set; }
    public int ItemId { get; set; }
    public string ItemCodeSnapshot { get; set; } = string.Empty;
    public string ItemNameSnapshot { get; set; } = string.Empty;
    public string UnitOfMeasureSnapshot { get; set; } = "Nos";
    public decimal Quantity { get; set; }
}