# Batch 21 — Production Planning Foundation

## Delivered scope

- Added Bill of Materials (BOM) master with finished-item snapshot, revision code, effective dates, status and notes.
- Added BOM component lines with component snapshots, quantity-per-finished-unit and scrap percentage.
- Added draft BOM creation with active-item validation, duplicate component protection, self-component protection and quantity precision checks.
- Added explicit BOM activation. Activating a later revision supersedes the prior active revision for that finished item and closes its effective period.
- Added material requirement calculation for a planned finished quantity.
- Material calculation applies component quantity-per and scrap percentage, rounds required quantities to three decimal places, and compares requirements with on-hand stock less confirmed customer-order reservations.
- Added planned production order records with sequential MO-YYYY-000001 document numbering, BOM revision snapshot, planned quantity and dates.
- Added cancellation for planned production orders.
- Added Production Planning navigation, BOM Master, Material Calculator and Production Orders screens.
- Added unit tests for material requirement arithmetic and precision.

## Safety and scope boundaries

- BOM and planned production order data are stored locally in the SQLite database.
- Material availability is a read-only calculation. It is not a stock reservation.
- Creating, activating or cancelling a BOM/production plan does not create stock movements.
- This batch does not consume raw materials, receive finished goods, calculate routing/capacity, post labour/overheads, or close production orders.
- Production orders can be planned even when material shortages exist; shortages are shown in the calculator.
- BOM activation is revision-controlled. Only one revision is active per finished item after a successful activation.
- This is a planning foundation, not a full manufacturing execution module.

## Validation

- Automated tests cover required material quantity, scrap application, invalid inputs and three-decimal rounding.
- Windows CI must pass restore, build, tests, publish and package before this batch is considered verified.
