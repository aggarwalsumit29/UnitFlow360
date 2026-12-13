# Batch 16 — Management Analytics

## Included
- Customer-wise consolidated analysis: order count, ordered quantity, gross order amount, discounts, net recorded order value and outstanding order quantity.
- Supplier-wise purchase analysis: purchase order count, ordered/accepted/pending quantity and recorded purchase-order line value.
- Monthly operations summary across customer orders, purchase orders, goods receipts and dispatches.
- All analysis follows the Reports Centre's inclusive From/To date filters.
- Add the three analysis tabs to the combined XLSX workbook and to the existing current-report print action.
- Add concise summary totals above each analysis grid.

## Definitions and safeguards
- Customer order value is recorded order value, not receipts, cash collected or profit.
- Supplier purchase order value is recorded PO line value, not payments or supplier balances.
- Outstanding quantity is the sum of open-order pending quantity; it is not a monetary receivable.
- Monthly activity is grouped by each document's own business date.
- Read-only calculations; no schema migration and no operational records are modified.
- Customer/supplier totals are based on snapshot code/name recorded on their documents.

## Verification
Windows CI and WPF acceptance are required. Check grouping for multiple documents per party, date filters across month boundaries, partial dispatch/receipt values, empty periods, and workbook/print output.
This branch is stacked on Batch 15 PR #17, itself dependent on Batch 14 PR #16 and all earlier prerequisites. Do not merge independently.
