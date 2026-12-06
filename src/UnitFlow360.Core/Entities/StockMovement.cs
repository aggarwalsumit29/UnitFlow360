namespace UnitFlow360.Core.Entities;

public sealed class StockMovement
{
    public int Id { get; set; }
    public string DocumentNumber { get; set; } = string.Empty;
    public string MovementType { get; set; } = string.Empty;
    public DateTime MovementDate { get; set; } = DateTime.Today;
    public string? Reference { get; set; }
    public string? Notes { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public ICollection<StockMovementLine> Lines { get; set; } = new List<StockMovementLine>();
}
