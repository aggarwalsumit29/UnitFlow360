# Batch 14 — Reports Centre

## Included
- Add a dedicated Reports Centre window accessible from the main application header.
- Provide date-filtered read-only reports for stock movements, customer sales orders, pending orders, supplier purchase orders, goods receipts, and dispatch/delivery.
- Display report row counts and relevant quantity/value totals.
- Export the currently displayed rows to CSV using the existing formula-injection-safe CSV exporter.
- Keep report reads separate from stock/order posting workflows.

## Date semantics
From and To dates are inclusive. Date filtering uses the business document date. Pending orders are selected from outstanding orders aged at least one day, then restricted to the selected order-date range.

## Data safety and limitations
This batch is read-only and adds no database migration. Purchase order value is the value recorded on purchase-order lines, not a payment ledger or supplier balance. Dispatch status is the current status stored on dispatch records. The report does not estimate financial profit, inventory valuation or payment balances.

## Verification
Windows CI and WPF acceptance testing are required before merge. This branch is stacked on Batch 13 and must not be merged ahead of its dependency.
