namespace UnitFlow360.Core.Entities;
public sealed class Item
{
    public int Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int CategoryId { get; set; }
    public ItemCategory? Category { get; set; }
    public string UnitOfMeasure { get; set; } = "Nos";
    public decimal ReorderLevel { get; set; }
    public decimal TargetStockLevel { get; set; }
    public int? PreferredSupplierId { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAtUtc { get; set; }
}