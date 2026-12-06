namespace UnitFlow360.Core.Entities;
public sealed class AuditEntry
{
 public long Id { get; set; }
 public DateTime OccurredAtUtc { get; set; } = DateTime.UtcNow;
 public string Action { get; set; } = "";
 public string EntityType { get; set; } = "";
 public string EntityKey { get; set; } = "";
 public string? Details { get; set; }
 public string UserName { get; set; } = "Local User";
}