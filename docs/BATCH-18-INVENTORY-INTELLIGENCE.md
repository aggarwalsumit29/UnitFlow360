# Batch 18 — Inventory Intelligence

## Included
- Read-only inventory intelligence service for active items.
- On-hand, reserved and available quantities.
- Last positive inbound date and stock-age days.
- Last stock movement date and days since movement.
- Movement classifications: Moving (<30 days), Slow-moving (30–89 days), Non-moving (90+ days); zero/negative stock is labelled separately.
- Indicative stock value using the latest positive recorded purchase-order unit cost per item.
- Missing-cost count so unvalued stock is visible.
- Inventory Intelligence report tab, CSV export and tenth worksheet in the combined Excel report.

## Valuation limitation
The item master does not maintain a cost basis and the stock ledger does not carry unit costs. Therefore this is an indicative estimate using the latest positive PO unit cost, not FIFO, weighted-average, landed-cost or accounting valuation. The total only includes items for which a recorded positive PO cost exists. No cost is fabricated for missing-cost items.

## Definitions
- Stock age is measured from the most recent positive Opening, Receipt or Adjustment movement. It is blank when no such inbound movement exists.
- Movement age uses the most recent stock movement of any type.
- Slow/non-moving classification is based on movement age, not stock age.
- Current stock quantities are not date-filtered; this tab reports the current position.

## Safety and verification
- Read-only; no schema migration and no operational data writes.
- Verify empty database, missing PO cost, no-movement stock, adjustment movements, date thresholds (29/30/89/90 days), reserved quantities and Excel/CSV output.
- Windows CI and runtime acceptance are required. Do not treat as release-ready until the stacked prerequisites and this batch are validated.
- Stacked on Batch 17 PR #20? No: this branch is based on Batch 17 PR #19, which itself depends on PR #18 and earlier batches. Do not merge independently.
