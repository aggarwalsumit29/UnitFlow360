# Batch 9 — Order-wise Packing and Dispatch Traceability

## Scope
Introduce a controlled packing stage between confirmed customer orders and dispatch. Packing is recorded against one customer order at a time; dispatch may still consolidate packed lines from multiple open orders for the same customer.

## Implemented
- Add packing document and packing line entities with party, order and item snapshots.
- Add a database migration for packing documents/lines and an optional packing-line reference on dispatch lines.
- Add order-wise partial packing with sequential packing document numbers.
- Show ordered, dispatched, packed-and-undispatched and remaining-to-pack quantities.
- Prevent cumulative over-packing, duplicate order lines, zero/negative quantities and quantities beyond three decimal places.
- Add a searchable packing register with CSV export.
- Add Packing navigation to the main application.
- Dispatch now requires sufficient packed-and-undispatched quantity; it allocates dispatch quantities to source packing lines and retains the packing reference on each dispatch line.
- Preserve partial dispatch behaviour and consolidated dispatch for multiple orders belonging to one customer.
- Include signed physical stocktake movements in dispatch on-hand validation.
- Add tests for partial packing, cumulative over-pack prevention, pack balance calculation, dispatch gating and dispatch-to-pack traceability.

## Quantity rules
For each order line:
- Remaining to pack = ordered quantity - dispatched quantity - packed quantity not yet dispatched.
- Packed available for dispatch = packed quantity - dispatch quantity already linked to those packing lines.
- Dispatch is rejected if the requested quantity exceeds packed available.
- Dispatch lines may split across multiple packing documents to preserve traceability.

Existing dispatch lines from before this feature remain valid with a null packing reference. Their dispatched quantities reduce the amount still eligible for packing.

## Database and upgrade
The migration adds PackingDocuments, PackingLines and nullable DispatchLines.PackingLineId. Existing dispatch records are retained and are not rewritten. The application migration runner applies the schema update on startup.

## Acceptance
CI must pass restore, build, automated tests, Windows x64 publish and package. WPF packing and dispatch screens still require acceptance testing on Windows using a disposable database before using live business data.
