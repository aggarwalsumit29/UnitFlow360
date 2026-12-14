using Microsoft.EntityFrameworkCore;
using UnitFlow360.Core.Entities;
using UnitFlow360.Infrastructure.Data;

namespace UnitFlow360.Infrastructure.Services;

public sealed record SupplierQuotationLineInput(int PurchaseRequestLineId, decimal UnitRate, decimal TaxPercent);
public sealed record SupplierQuotationComparisonRow(string QuotationNumber, int SupplierId, string SupplierName,
    DateTime QuotationDate, DateTime? ValidUntil, int? DeliveryLeadTimeDays, decimal FreightCharges,
    decimal OtherCharges, decimal Subtotal, decimal TaxTotal, decimal LandedTotal, string Status);
public sealed record PartyReturnLineInput(int DispatchLineId, decimal Quantity, string Disposition = "Restock");
public sealed record PartyReturnableLine(int DispatchLineId, string DispatchNumber, int ItemId,
    string ItemCode, string ItemName, string Unit, decimal Dispatched, decimal Returned, decimal Pending);
public sealed record PartyReturnRegisterRow(string ReturnNumber, DateTime ReturnDate, string PartyName,
    string? Reference, int LineCount, decimal TotalQuantity);
public sealed record PartyReturnDispositionSummaryRow(string Disposition, int LineCount, decimal TotalQuantity);

public sealed class SupplierQuotationService
{
    private readonly Func<UnitFlow360DbContext> _factory;
    public SupplierQuotationService() : this(DatabaseBootstrapper.CreateDbContext) { }
    public SupplierQuotationService(Func<UnitFlow360DbContext> factory) => _factory = factory;

    public string SaveQuotation(string requestNumber, int supplierId, DateTime quotationDate,
        DateTime? validUntil, int? deliveryLeadTimeDays, decimal freightCharges, decimal otherCharges,
        IEnumerable<SupplierQuotationLineInput> lines, string? paymentTerms = null, string? notes = null)
    {
        ArgumentNullException.ThrowIfNull(lines);
        var inputs = lines.ToList();
        if (inputs.Count == 0) throw new InvalidOperationException("Enter at least one quoted item.");
        if (inputs.Any(x => x.UnitRate < 0 || decimal.Round(x.UnitRate, 2) != x.UnitRate
            || x.TaxPercent < 0 || x.TaxPercent > 100 || decimal.Round(x.TaxPercent, 2) != x.TaxPercent))
            throw new InvalidOperationException("Rates must be non-negative and tax must be between 0 and 100, up to 2 decimals.");
        if (inputs.GroupBy(x => x.PurchaseRequestLineId).Any(g => g.Count() > 1))
            throw new InvalidOperationException("A requested item can appear only once in a supplier quotation.");
        if (freightCharges < 0 || otherCharges < 0 || decimal.Round(freightCharges, 2) != freightCharges
            || decimal.Round(otherCharges, 2) != otherCharges)
            throw new InvalidOperationException("Freight and other charges must be non-negative amounts with up to 2 decimals.");
        if (validUntil.HasValue && validUntil.Value.Date < quotationDate.Date)
            throw new InvalidOperationException("Quotation validity cannot end before its quotation date.");
        if (deliveryLeadTimeDays < 0) throw new InvalidOperationException("Delivery lead time cannot be negative.");

        using var db = _factory();
        var request = db.PurchaseRequests.Include(x => x.Lines).SingleOrDefault(x => x.RequestNumber == requestNumber)
            ?? throw new InvalidOperationException("Purchase request was not found.");
        if (request.Status != "Approved") throw new InvalidOperationException("Only approved purchase requests can receive quotations.");
        if (request.PurchaseOrderNumber is not null) throw new InvalidOperationException("This request has already been converted to a purchase order.");
        var supplier = db.Suppliers.SingleOrDefault(x => x.Id == supplierId && x.IsActive)
            ?? throw new InvalidOperationException("Select an active supplier.");
        var requestLines = request.Lines.ToDictionary(x => x.Id);
        if (inputs.Any(x => !requestLines.ContainsKey(x.PurchaseRequestLineId)))
            throw new InvalidOperationException("A quoted item does not belong to the selected purchase request.");
        var prefix = $"QT-{quotationDate:yyyy}-";
        var last = db.SupplierQuotations.Where(x => x.QuotationNumber.StartsWith(prefix))
            .Select(x => x.QuotationNumber).OrderByDescending(x => x).FirstOrDefault();
        var next = 1;
        if (last is not null && int.TryParse(last[prefix.Length..], out var parsed)) next = parsed + 1;
        var quote = new SupplierQuotation
        {
            QuotationNumber = prefix + next.ToString("D6"), PurchaseRequestId = request.Id,
            SupplierId = supplier.Id, SupplierCodeSnapshot = supplier.Code, SupplierNameSnapshot = supplier.Name,
            QuotationDate = quotationDate.Date, ValidUntil = validUntil?.Date,
            DeliveryLeadTimeDays = deliveryLeadTimeDays, FreightCharges = freightCharges,
            OtherCharges = otherCharges, PaymentTerms = Clean(paymentTerms), Notes = Clean(notes), Status = "Received"
        };
        foreach (var input in inputs)
        {
            var source = requestLines[input.PurchaseRequestLineId];
            quote.Lines.Add(new SupplierQuotationLine
            {
                PurchaseRequestLineId = source.Id, ItemId = source.ItemId,
                ItemCodeSnapshot = source.ItemCodeSnapshot, ItemNameSnapshot = source.ItemNameSnapshot,
                UnitOfMeasureSnapshot = source.UnitOfMeasureSnapshot, QuotedQuantity = source.RequestedQuantity,
                UnitRate = input.UnitRate, TaxPercent = input.TaxPercent
            });
        }
        db.SupplierQuotations.Add(quote);
        db.SaveChanges();
        return quote.QuotationNumber;
    }

    public IReadOnlyList<SupplierQuotationComparisonRow> CompareQuotations(string requestNumber)
    {
        using var db = _factory();
        var request = db.PurchaseRequests.SingleOrDefault(x => x.RequestNumber == requestNumber)
            ?? throw new InvalidOperationException("Purchase request was not found.");
        var quotations = db.SupplierQuotations.AsNoTracking().Include(x => x.Lines)
            .Where(x => x.PurchaseRequestId == request.Id).ToList();
        return quotations.Select(x =>
        {
            var subtotal = x.Lines.Sum(l => l.QuotedQuantity * l.UnitRate);
            var tax = x.Lines.Sum(l => l.QuotedQuantity * l.UnitRate * l.TaxPercent / 100m);
            return new SupplierQuotationComparisonRow(x.QuotationNumber, x.SupplierId, x.SupplierNameSnapshot,
                x.QuotationDate, x.ValidUntil, x.DeliveryLeadTimeDays, x.FreightCharges, x.OtherCharges,
                subtotal, tax, subtotal + tax + x.FreightCharges + x.OtherCharges, x.Status);
        }).OrderBy(x => x.LandedTotal).ThenBy(x => x.DeliveryLeadTimeDays).ToList();
    }

    public string SelectQuotationAndCreatePurchaseOrder(string quotationNumber, DateTime orderDate, DateTime? expectedDate)
    {
        using var db = _factory();
        using var transaction = db.Database.BeginTransaction();
        var quote = db.SupplierQuotations.Include(x => x.Lines).Include(x => x.PurchaseRequest)
            .ThenInclude(x => x!.Lines).SingleOrDefault(x => x.QuotationNumber == quotationNumber)
            ?? throw new InvalidOperationException("Supplier quotation was not found.");
        if (quote.Status != "Received") throw new InvalidOperationException("Only an unselected quotation can be selected.");
        if (quote.ValidUntil.HasValue && quote.ValidUntil.Value.Date < orderDate.Date)
            throw new InvalidOperationException("This quotation has expired.");
        if (quote.Lines.Count != quote.PurchaseRequest!.Lines.Count
            || quote.PurchaseRequest.Lines.Any(r => quote.Lines.All(q => q.PurchaseRequestLineId != r.Id)))
            throw new InvalidOperationException("The quotation must include every item in the purchase request before it can be selected.");
        var costs = quote.Lines.Select(x => new PurchaseRequestCostInput(x.ItemId, x.UnitRate)).ToList();
        var procurement = new ProcurementService(_factory);
        var poNumber = procurement.ConvertApprovedRequestToPurchaseOrder(db,
            quote.PurchaseRequest.RequestNumber, quote.SupplierId, orderDate, expectedDate, costs,
            quote.QuotationNumber, $"Selected supplier quotation {quote.QuotationNumber}. Freight: {quote.FreightCharges:0.00}; Other charges: {quote.OtherCharges:0.00}");
        quote.Status = "Selected";
        db.SaveChanges();
        transaction.Commit();
        return poNumber;
    }

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}

public sealed class PartyMaterialReturnService
{
    private readonly Func<UnitFlow360DbContext> _factory;
    public PartyMaterialReturnService() : this(DatabaseBootstrapper.CreateDbContext) { }
    public PartyMaterialReturnService(Func<UnitFlow360DbContext> factory) => _factory = factory;

    public IReadOnlyList<PartyReturnableLine> GetReturnableLines(int partyId)
    {
        using var db = _factory();
        var dispatches = db.DispatchLines.AsNoTracking().Include(x => x.DispatchDocument)
            .Where(x => x.DispatchDocument!.PartyId == partyId && x.DispatchDocument.Status == "Posted").ToList();
        var ids = dispatches.Select(x => x.Id).ToList();
        var returned = db.PartyMaterialReturnLines.AsNoTracking().Where(x => ids.Contains(x.DispatchLineId))
            .ToList().GroupBy(x => x.DispatchLineId)
            .ToDictionary(g => g.Key, g => g.Sum(y => y.Quantity));
        return dispatches.Select(x => new PartyReturnableLine(x.Id, x.DispatchDocument!.DispatchNumber,
            x.ItemId, x.ItemCodeSnapshot, x.ItemNameSnapshot, x.UnitOfMeasureSnapshot,
            x.Quantity, returned.GetValueOrDefault(x.Id), Math.Max(0m, x.Quantity - returned.GetValueOrDefault(x.Id))))
            .Where(x => x.Pending > 0).OrderBy(x => x.DispatchNumber).ThenBy(x => x.ItemCode).ToList();
    }

    public string ReceiveReturn(int partyId, DateTime returnDate, IEnumerable<PartyReturnLineInput> lines,
        string? reference = null, string? notes = null)
    {
        ArgumentNullException.ThrowIfNull(lines);
        var inputs = lines.Select(x => x with { Disposition = x.Disposition?.Trim() ?? string.Empty }).ToList();
        if (inputs.Count == 0) throw new InvalidOperationException("Add at least one returned item.");
        if (inputs.Any(x => x.DispatchLineId <= 0 || x.Quantity <= 0 || decimal.Round(x.Quantity, 3) != x.Quantity
            || !IsValidDisposition(x.Disposition)))
            throw new InvalidOperationException("Return quantities must be positive with at most 3 decimal places, and each line must have a valid inspection disposition.");
        if (inputs.GroupBy(x => x.DispatchLineId).Any(g => g.Count() > 1))
            throw new InvalidOperationException("A dispatched item can appear only once in a return.");

        using var db = _factory();
        using var tx = db.Database.BeginTransaction();
        var party = db.Parties.SingleOrDefault(x => x.Id == partyId && x.IsActive)
            ?? throw new InvalidOperationException("Select an active party.");
        var ids = inputs.Select(x => x.DispatchLineId).ToList();
        var sourceLines = db.DispatchLines.Include(x => x.DispatchDocument)
            .Where(x => ids.Contains(x.Id)).ToList();
        if (sourceLines.Count != ids.Count || sourceLines.Any(x => x.DispatchDocument!.PartyId != partyId
            || x.DispatchDocument.Status != "Posted"))
            throw new InvalidOperationException("Every returned item must belong to a posted dispatch for the selected party.");
        var prior = db.PartyMaterialReturnLines.Where(x => ids.Contains(x.DispatchLineId))
            .ToList().GroupBy(x => x.DispatchLineId)
            .ToDictionary(g => g.Key, g => g.Sum(y => y.Quantity));
        var source = sourceLines.ToDictionary(x => x.Id);
        foreach (var line in inputs)
        {
            var pending = source[line.DispatchLineId].Quantity - prior.GetValueOrDefault(line.DispatchLineId);
            if (line.Quantity > pending)
                throw new InvalidOperationException($"Return quantity exceeds quantity sent for {source[line.DispatchLineId].ItemCodeSnapshot}. Returnable: {pending:0.###}.");
        }
        var prefix = $"PRT-{returnDate:yyyy}-";
        var last = db.PartyMaterialReturns.Where(x => x.ReturnNumber.StartsWith(prefix))
            .Select(x => x.ReturnNumber).OrderByDescending(x => x).FirstOrDefault();
        var next = 1;
        if (last is not null && int.TryParse(last[prefix.Length..], out var parsed)) next = parsed + 1;
        var number = prefix + next.ToString("D6");
        var doc = new PartyMaterialReturn
        {
            ReturnNumber = number, ReturnDate = returnDate.Date, PartyId = party.Id,
            PartyCodeSnapshot = party.Code, PartyNameSnapshot = party.Name,
            Reference = Clean(reference), Notes = Clean(notes)
        };
        var restockMovement = new StockMovement
        {
            DocumentNumber = NextStockDocumentNumber(db, returnDate), MovementType = "Receipt",
            MovementDate = returnDate.Date, Reference = number, Notes = $"Inspected party return {number}: accepted for usable stock"
        };
        var holdMovement = new StockMovement
        {
            DocumentNumber = NextStockDocumentNumber(db, returnDate, 1), MovementType = "Quarantine",
            MovementDate = returnDate.Date, Reference = number, Notes = $"Inspected party return {number}: held from usable stock pending disposition"
        };
        foreach (var input in inputs)
        {
            var line = source[input.DispatchLineId];
            doc.Lines.Add(new PartyMaterialReturnLine
            {
                DispatchLineId = line.Id, ItemId = line.ItemId, ItemCodeSnapshot = line.ItemCodeSnapshot,
                ItemNameSnapshot = line.ItemNameSnapshot, UnitOfMeasureSnapshot = line.UnitOfMeasureSnapshot,
                Quantity = input.Quantity, Disposition = input.Disposition
            });
            var movement = input.Disposition == "Restock" ? restockMovement : holdMovement;
            movement.Lines.Add(new StockMovementLine
            {
                ItemId = line.ItemId, ItemCodeSnapshot = line.ItemCodeSnapshot,
                ItemNameSnapshot = line.ItemNameSnapshot, UnitOfMeasureSnapshot = line.UnitOfMeasureSnapshot,
                Quantity = input.Quantity
            });
        }
        db.PartyMaterialReturns.Add(doc);
        if (restockMovement.Lines.Count > 0) db.StockMovements.Add(restockMovement);
        if (holdMovement.Lines.Count > 0) db.StockMovements.Add(holdMovement);
        db.SaveChanges();
        tx.Commit();
        return number;
    }

    public IReadOnlyList<PartyReturnRegisterRow> GetReturns(string? search = null)
    {
        using var db = _factory();
        var query = db.PartyMaterialReturns.AsNoTracking().Include(x => x.Lines).AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(x => x.ReturnNumber.Contains(term) || x.PartyNameSnapshot.Contains(term)
                || (x.Reference != null && x.Reference.Contains(term)));
        }
        return query.OrderByDescending(x => x.ReturnDate).ThenByDescending(x => x.Id).ToList()
            .Select(x => new PartyReturnRegisterRow(x.ReturnNumber, x.ReturnDate, x.PartyNameSnapshot,
                x.Reference, x.Lines.Count, x.Lines.Sum(y => y.Quantity))).ToList();
    }

    public IReadOnlyList<PartyReturnDispositionSummaryRow> GetDispositionSummary(DateTime? fromDate = null, DateTime? toDate = null)
    {
        if (fromDate.HasValue && toDate.HasValue && fromDate.Value.Date > toDate.Value.Date)
            throw new InvalidOperationException("The start date cannot be after the end date.");
        using var db = _factory();
        var query = db.PartyMaterialReturnLines.AsNoTracking()
            .Include(x => x.PartyMaterialReturn).AsQueryable();
        if (fromDate.HasValue)
            query = query.Where(x => x.PartyMaterialReturn!.ReturnDate >= fromDate.Value.Date);
        if (toDate.HasValue)
            query = query.Where(x => x.PartyMaterialReturn!.ReturnDate < toDate.Value.Date.AddDays(1));
        return query.ToList().GroupBy(x => x.Disposition)
            .Select(g => new PartyReturnDispositionSummaryRow(g.Key, g.Count(), g.Sum(x => x.Quantity)))
            .OrderBy(x => x.Disposition).ToList();
    }

    public static bool IsValidDisposition(string? disposition)
        => disposition is "Restock" or "Quarantine" or "Repair" or "Reject" or "Scrap";

    private static string NextStockDocumentNumber(UnitFlow360DbContext db, DateTime date, int offset = 0)
    {
        var prefix = $"ST-{date:yyyy}-";
        var last = db.StockMovements.Where(x => x.DocumentNumber.StartsWith(prefix))
            .Select(x => x.DocumentNumber).OrderByDescending(x => x).FirstOrDefault();
        var next = 1;
        if (last is not null && int.TryParse(last[prefix.Length..], out var parsed)) next = parsed + 1;
        return prefix + (next + offset).ToString("D6");
    }
    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
