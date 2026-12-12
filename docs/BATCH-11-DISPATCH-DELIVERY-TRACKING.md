# Batch 11 — Dispatch Delivery Status Tracking

## Implemented
- Add a dispatch status history table with timestamps, status, receiver name and update notes.
- Automatically record the initial Posted event when a dispatch is created, for both single-order and consolidated dispatches.
- Add a controlled delivery lifecycle: Posted -> In Transit -> Delivered or Delivery Failed.
- Allow failed deliveries to be moved back to In Transit for another attempt, or marked Delivered.
- Delivered dispatches are terminal and cannot be reopened through the standard workflow.
- Require a receiver name when marking a dispatch Delivered.
- Save the current dispatch status and history entry in one database transaction.
- Add a delivery tracking window from the Dispatch Register.
- Show status history with local display timestamps.
- Add transition-rule tests.

## Data safety
- Dispatch stock issue and sales-order fulfilment quantities are not changed by delivery status updates.
- History is append-only through this UI; every update creates a separate timestamped row.
- Migration adds a new history table and does not rewrite existing dispatch records.

## Verification
CI must pass restore, build, all tests, Windows x64 publish and package. Test migration against a copy of a pre-existing database and verify existing dispatches remain Posted. WPF acceptance testing is required on Windows.
