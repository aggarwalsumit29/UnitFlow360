# Batch 8 — Physical Stocktake and Reconciliation

## Implemented
- Add a physical stocktake window from the Inventory screen.
- Load active item codes, names, units and current system quantities.
- Allow the operator to enter counts only for physically checked items; blank counts are excluded.
- Calculate and display variance before posting.
- Validate non-negative counts, maximum three decimal places, duplicate item lines and active item references.
- Recalculate book balances inside the posting transaction to avoid relying on stale screen quantities.
- Post all variances atomically as one StocktakeDelta movement document. Positive deltas increase stock and negative deltas decrease stock.
- Preserve the adjustment in the existing stock movement ledger and item running balance.
- Reject no-op stocktakes and avoid creating empty documents.
- Add automated tests for positive/negative variance, zero-to-positive count, validation, no-op handling and stocktake item preview.

## Database
No schema migration is required. The stocktake is stored in the existing StockMovements and StockMovementLines tables using the StocktakeDelta movement type. The signed line quantity records the variance, while the document notes and movement type identify the physical count adjustment.

## Verification
CI must pass restore, build, tests, Windows x64 publish and package. WPF interaction still requires acceptance testing on Windows using a disposable database before use with live business data.

## Important operating note
A stocktake corrects the book quantity to the counted quantity for the selected items. It does not reserve stock or change customer orders. The operator should count one item at a time and leave uncounted items blank.
