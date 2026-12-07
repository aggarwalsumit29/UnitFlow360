namespace UnitFlow360.Core.Entities;

public sealed class PriceListEntry
{
    public int Id { get; set; }
    public string PriceListName { get; set; } = string.Empty;
    public int ItemId { get; set; }
    public decimal UnitPrice { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAtUtc { get; set; }
}