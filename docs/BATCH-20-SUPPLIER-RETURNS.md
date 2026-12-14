# Batch 20 — Supplier Returns and Replacement Tracking

## Included
- Supplier returns are created against a posted goods receipt.
- Return quantities are validated against accepted GRN quantities less all earlier supplier returns.
- Return issuance creates an auditable stock Issue movement and reduces usable on-hand stock.
- Return type can be Replacement or Credit.
- Replacement receipts are recorded as stock Receipt movements and increase usable stock.
- Partial replacement receipts are supported and outstanding replacement quantities remain visible.
- Credit returns can be marked settled as an operational status update.
- Supplier return register and line-level follow-up screen.
- EF Core migration and model snapshot updates.
- Quantity-boundary tests for returnable and replacement-pending calculations.

## Controls
- Rejected GRN quantities cannot be returned as accepted stock.
- A return must link to a posted GRN and its original received line.
- Cumulative returns cannot exceed accepted quantity.
- Return issue is blocked when current on-hand stock is insufficient.
- Replacement receipt cannot exceed the remaining replacement quantity.
- Return issuance and its stock movement are committed in one database transaction.
- Replacement receipt and its stock movement are committed in one database transaction.
- Marking a credit settled does not create a bank, cash, supplier-ledger or accounting transaction; it records workflow status only.

## Limitations
- One return document is linked to one original goods receipt.
- The current screen issues one selected item line at a time; the service supports multiple lines in one return.
- Supplier debit notes, accounting entries, GST adjustments and supplier balance settlement are not implemented.
- Replacement receipt is linked to the supplier return number and is not a new GRN against a PO.

## Validation required
- Apply the migration to an existing database and a clean database.
- Test partial and full returns, repeat returns, over-returns, insufficient stock, partial/full replacements, credit settlement and duplicate/invalid line references.
- Verify stock ledger balance after issue and replacement receipt.
- Complete Windows x64 CI build, tests and package upload before release.
