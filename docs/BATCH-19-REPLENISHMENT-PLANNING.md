# Batch 19 — Replenishment Planning

## Included
- Read-only replenishment planning report for active items.
- Calculates on-hand, reserved and available quantities using the stock ledger and open customer-order reservations.
- Calculates outstanding quantities on confirmed purchase orders after accepted goods receipts.
- Shows projected available quantity after outstanding purchase orders are received.
- Suggests purchase quantity to reach the configured target stock level, while considering available stock and open PO quantities.
- Displays a recommendation state: Purchase suggested, Covered by open PO, Review target stock, Set reorder level or No action.
- Dedicated Replenishment Planning window accessible from the main navigation.
- Refresh and CSV export.

## Calculation rules
- An item is eligible for a purchase suggestion only when its reorder level is greater than zero and available stock is at or below that level.
- Target quantity is the greater of target stock level and reorder level.
- Suggested quantity = max(0, target quantity - available quantity - open PO quantity).
- Open PO quantity includes only confirmed/partially received purchase orders and subtracts accepted quantities already recorded in goods receipts.
- Reservations reduce available stock; pending customer demand is not counted twice.
- The report is advisory. It does not create purchase requests or purchase orders and does not modify inventory.

## Safety and verification
- Read-only; no schema migration and no operational data writes.
- Verify no reorder level, target below reorder level, reserved customer demand, multiple open POs, partial GRNs, fully received POs, draft POs, empty inventory and CSV formula-injection safety.
- Automated tests cover suggestion arithmetic and negative-input validation.
- Windows CI/build and runtime acceptance are required before release.
- Stacked on Batch 18 PR #20 and its preceding reporting/dashboard batches. Do not merge independently.
