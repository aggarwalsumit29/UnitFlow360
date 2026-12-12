# Batch 12 — Printable Packing List

## Implemented
- Add a read-only packing slip query using the posted packing document and its saved order/customer/item snapshots.
- Include packing number/date, customer, sales order, notes, item code/description/unit and packed quantity.
- Add an A4-style packing list preview with line count and total packed quantity.
- Add a Print Packing List action to the Packing Register for the selected document.
- Support a physical printer or Microsoft Print to PDF through the Windows print dialog.
- Add tests for packing slip total quantity calculation.

## Data safety
The packing list is read-only. Printing does not alter packed quantities, dispatch eligibility, stock or order balances.

## Verification
CI must pass restore, build, all tests, Windows x64 publish and package. Test printing and PDF output on Windows with a disposable database.
