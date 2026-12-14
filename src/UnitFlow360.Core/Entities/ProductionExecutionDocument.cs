namespace UnitFlow360.Core.Entities;

public sealed class ProductionExecutionDocument
{
    public int Id { get; set; }
    public string DocumentNumber { get; set; } = string.Empty;
    public string DocumentType { get; set; } = string.Empty;
    public int ProductionOrderId { get; set; }
    public ProductionOrder? ProductionOrder { get; set; }
    public int StockMovementId { get; set; }
    public DateTime DocumentDate { get; set; } = DateTime.Today;
    public string? Notes { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public ICollection<ProductionExecutionLine> Lines { get; set; } = new List<ProductionExecutionLine>();
}