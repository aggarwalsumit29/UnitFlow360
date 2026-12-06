# Batch 69 — Procurement Foundation (30 Features)

## Implemented

1. Purchase order header persistence.
2. Purchase order line persistence.
3. Supplier ID linkage with restricted deletion.
4. Supplier code snapshot on purchase order.
5. Supplier name snapshot on purchase order.
6. Purchase order date.
7. Expected delivery date.
8. Supplier reference field.
9. Purchase order notes.
10. Purchase order line item snapshots (code, name, unit).
11. Ordered quantity with three-decimal precision.
12. Unit cost with two-decimal precision.
13. Automatic yearly sequential purchase order numbering.
14. Draft purchase order creation.
15. Active supplier validation.
16. Active item validation.
17. Duplicate item prevention within a purchase order.
18. Expected date validation.
19. Purchase order confirmation workflow.
20. Purchase order register search by number, supplier and supplier reference.
21. Purchase order status filtering.
22. Ordered quantity and order value summary.
23. Accepted quantity summary from posted receipts.
24. Pending quantity summary (ordered less accepted).
25. Goods receipt note persistence and sequential yearly GRN numbering.
26. Supplier challan number capture.
27. Partial receipt against confirmed purchase orders.
28. Separate accepted and rejected quantity capture with rejection reason.
29. Accepted goods create stock-in ledger movements atomically with the GRN.
30. Purchase order status automatically changes to PartiallyReceived or Received as accepted quantities are posted.

## Screens and exports

- Main-window Procurement shortcut.
- Purchase Orders register with search, status filter, refresh and CSV export.
- New Purchase Order editor with multi-line entry and order value display.
- Confirm Purchase Order action.
- Goods Receipt editor with pending quantity checks.
- Goods Receipts register with search and CSV export.

## Important rules

- Only accepted goods increase on-hand stock.
- Rejected quantities are recorded but do not count as accepted receipts; they remain outstanding on the purchase order for replacement or later acceptance.
- Receipts cannot exceed remaining ordered quantity.
- Receipt lines must belong to the selected purchase order.
- Receipt posting and stock ledger posting occur in one database transaction.
- Draft, cancelled, and fully received purchase orders cannot receive goods.
- This batch does not yet implement supplier quotations, supplier returns, purchase invoices, or payments.

## Manual test checklist

1. Create a purchase order with multiple active items and save as draft.
2. Confirm the order and verify its status changes to Ordered.
3. Receive only part of one line; verify status becomes PartiallyReceived.
4. Verify accepted quantity increases inventory and rejected quantity does not.
5. Attempt to receive more than the pending quantity; verify it is blocked.
6. Receive remaining accepted quantities; verify status becomes Received.
7. Verify a fully received order cannot receive more goods.
8. Verify PO and GRN registers, search filters and CSV exports.
9. Restart the app and verify purchase and receipt history persists.
10. Upgrade a database containing earlier inventory and sales records; verify existing data remains intact.

This batch is committed to the main branch and requires CI packaging plus manual Windows acceptance testing.
