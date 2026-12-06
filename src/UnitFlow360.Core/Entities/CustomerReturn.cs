namespace UnitFlow360.Core.Entities;
public sealed class CustomerReturn
{
 public int Id { get; set; }
 public string ReturnNumber { get; set; } = "";
 public int DispatchDocumentId { get; set; }
 public DispatchDocument? DispatchDocument { get; set; }
 public DateTime ReturnDate { get; set; } = DateTime.Today;
 public string Reason { get; set; } = "";
 public string Status { get; set; } = "Inspected";
 public string? Notes { get; set; }
 public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
 public ICollection<CustomerReturnLine> Lines { get; set; } = new List<CustomerReturnLine>();
}
public sealed class CustomerReturnLine
{
 public int Id { get; set; }
 public int CustomerReturnId { get; set; }
 public CustomerReturn? CustomerReturn { get; set; }
 public int DispatchLineId { get; set; }
 public int ItemId { get; set; }
 public decimal Quantity { get; set; }
 public string Disposition { get; set; } = "Usable";
 public string? InspectionNotes { get; set; }
}