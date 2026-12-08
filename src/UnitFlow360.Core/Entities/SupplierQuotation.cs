namespace UnitFlow360.Core.Entities;

public sealed class SupplierQuotation
{
    public int Id { get; set; }
    public string QuotationNumber { get; set; } = string.Empty;
    public int PurchaseRequestId { get; set; }
    public PurchaseRequest? PurchaseRequest { get; set; }
    public int SupplierId { get; set; }
    public string SupplierCodeSnapshot { get; set; } = string.Empty;
    public string SupplierNameSnapshot { get; set; } = string.Empty;
    public DateTime QuotationDate { get; set; } = DateTime.Today;
    public DateTime? ValidUntil { get; set; }
    public int? DeliveryLeadTimeDays { get; set; }
    public decimal FreightCharges { get; set; }
    public decimal OtherCharges { get; set; }
    public string? PaymentTerms { get; set; }
    public string? Notes { get; set; }
    public string Status { get; set; } = "Received";
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public ICollection<SupplierQuotationLine> Lines { get; set; } = new List<SupplierQuotationLine>();
}