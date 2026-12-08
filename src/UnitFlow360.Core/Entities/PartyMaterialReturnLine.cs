namespace UnitFlow360.Core.Entities;

public sealed class PartyMaterialReturnLine
{
    public int Id { get; set; }
    public int PartyMaterialReturnId { get; set; }
    public PartyMaterialReturn? PartyMaterialReturn { get; set; }
    public int DispatchLineId { get; set; }
    public int ItemId { get; set; }
    public string ItemCodeSnapshot { get; set; } = string.Empty;
    public string ItemNameSnapshot { get; set; } = string.Empty;
    public string UnitOfMeasureSnapshot { get; set; } = "Nos";
    public decimal Quantity { get; set; }
    public string Disposition { get; set; } = "Restock";
}