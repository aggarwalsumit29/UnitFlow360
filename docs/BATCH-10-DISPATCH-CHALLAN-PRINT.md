# Batch 10 — Dispatch Challan Print Preview

## Implemented
- Add a read-only dispatch challan data query from the posted dispatch register.
- Include dispatch number/date, customer code/name, related sales order numbers, transporter, vehicle, LR/bilty, notes, item snapshots and dispatched quantities.
- Add a printable A4-style challan preview with an item table and total quantity.
- Add a Print Challan action for the selected dispatch register row.
- Support physical printer output or saving through the Windows "Microsoft Print to PDF" printer.
- Keep printing read-only; it does not alter dispatch, stock or order balances.
- Add unit tests for challan total quantity calculation.

## Verification
- Windows CI must pass restore, build, all tests, self-contained x64 publish and package before this batch is considered verified.
- The preview and physical/PDF printer selection require Windows acceptance testing.
- Test with a disposable database and confirm the printed challan matches the posted dispatch.

## Dependency
This batch is based on Batch 9 (PR #12) and must be integrated after Batch 9.
