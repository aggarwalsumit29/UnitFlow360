# Batch 17 — Dashboard KPIs and Management Trends

## Included
- Retain existing inventory, customer, supplier, order, ageing and current-month dispatch KPI cards.
- Add top five customers by recorded net order value, with order count and outstanding quantity.
- Add top five suppliers by recorded purchase-order line value, with PO count and pending quantity.
- Add a rolling six-month activity grid for customer orders/value, purchase orders/value and dispatch count/quantity.
- Add a current-month-to-date versus previous-month comparison line.
- Dashboard refresh recalculates the added panels from the existing local services.

## Definitions
- Customer values are recorded order values, not collections, cash receipts or profit.
- Supplier values are recorded PO line values, not payments or supplier balances.
- Outstanding and pending quantities are operational quantities, not monetary balances.
- The current month is month-to-date; previous month is the complete previous calendar month.
- Six-month trend uses document business dates and includes the current calendar month.

## Safety and verification
- Read-only dashboard calculations; no schema migration or operational writes.
- Windows CI/build and runtime acceptance required, including empty data, month/year boundaries, partial dispatch/receipt, inactive parties in historical snapshots and refresh behavior.
- This branch is stacked on Batch 16 PR #18, Batch 15 PR #17, Batch 14 PR #16 and earlier prerequisites. Do not merge independently.
