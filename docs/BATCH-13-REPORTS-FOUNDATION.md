# Batch 13 — Reports foundation and stock movement report

## Included
- Add a read-only stock movement report service over the existing stock movement ledger.
- Filter by inclusive from/to dates, movement type, item code/name, document number, reference and notes.
- Sort results chronologically, then by document number and item code.
- Export the exact report rows to UTF-8-compatible CSV using the existing formula-injection-safe CSV writer.
- Validate reversed date ranges and support either open-ended date boundary.
- Add automated tests for date validation and CSV output.

## Data safety
This batch is read-only. It introduces no database migration and does not change stock quantities, reservations, dispatches or order balances.

## Scope note
This is the reporting foundation and first report only. The central WPF Reports Centre, stock valuation, customer/supplier reports, PDF and native Excel workbook exports remain subsequent work. No valuation is inferred because the current stock ledger does not establish a complete costing policy.
