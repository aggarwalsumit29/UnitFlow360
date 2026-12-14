# UnitFlow360 Development Plan

## Milestone 0 — Foundation

- [x] Confirm single-user, single-computer operating model.
- [x] Select C#, WPF, .NET 10 LTS, EF Core, and SQLite.
- [x] Define public-repository data-safety rules.
- [ ] Create solution and project structure.
- [ ] Add automated build and test workflow.

**Acceptance:** the solution restores, builds, and runs on a supported Windows development machine; CI can build and run tests.

## Milestone 1 — Application shell and data foundation

- Main window and navigation shell.
- Centralized application-data path.
- SQLite connection and database initialization.
- EF Core migrations.
- Logging and friendly error handling.
- Backup and restore foundation.

**Acceptance:** application starts without internet, initializes its local database, and does not store the database in the installation directory.

## Milestone 2 — Master management

- Items and categories.
- Parties / customers.
- Suppliers.
- Units of measure.
- Warehouses / stock locations.
- Transporters.
- Price lists and party discounts.

**Acceptance:** masters can be created, searched, edited under controlled rules, and validated.

## Milestone 3 — Inventory

- [x] Opening stock, stock receipts and issues (initial movement ledger foundation).
- [x] Stock ledger persistence and item-level on-hand calculation.
- [x] Item-wise transaction ledger with chronological stock-in, stock-out, and running balance.
- [x] Export inventory balances and item-wise stock ledgers to UTF-8 CSV.
- [x] Prevent stock issues and downward adjustments from creating negative on-hand balances.
- [x] On-hand, reserved, and available quantities (confirmed customer orders reserve stock; dispatch release remains pending).
- [x] Reorder and low-stock indicators.
- [x] Read-only replenishment planning using available stock, reservations and outstanding purchase orders.

**Acceptance:** every stock change is traceable and ledger balances reconcile with current stock.

## Milestone 4 — Procurement

- [x] Purchase order register and draft purchase order entry.
- [ ] Purchase requests and supplier quotations.
- [ ] Quotation comparison.
- [x] Confirmed purchase orders with supplier and item snapshots.
- [x] Partial goods receipts with accepted/rejected quantities.
- [x] Accepted goods post stock receipts in the same database transaction as the GRN.
- [x] Supplier returns against posted GRNs, stock return movements, replacement tracking and credit-settlement status (Batch 20; accounting settlement excluded).
- [x] Purchase history, pending quantities, and purchase order CSV export.
- [x] Goods receipt register and CSV export.
- [x] Procurement dashboard: open and overdue purchase orders, pending quantity/value, current-month order value and accepted/rejected receipts.
- [x] Supplier purchase summary with order count, quantities, ordered value, last order date, search and date-range filters.
- [x] Item-wise purchase history with ordered/accepted/rejected/pending quantities, average cost and last cost.
- [x] Overdue purchase order report with pending lines, quantity, value and days overdue.
- [x] Calendar-year monthly purchase and receipt summary with all 12 months represented.
- [x] CSV exports for supplier, item, overdue and monthly procurement reports.

**Acceptance:** partial receipts update outstanding purchase quantities correctly.

## Milestone 5 — Customer orders and fulfilment

- [x] Sales order register with search by order number and customer.
- [x] Filter orders by status and order-date range.
- [x] Display line count, total quantity, gross value, discount and net value.
- [x] Highlight confirmed orders whose required-by date has passed.
- [x] Export filtered sales order register to UTF-8 CSV.
- [x] Create and edit draft orders with validated customer, item, quantity, price and discount snapshots.
- [x] Confirm orders only when available stock covers the requested quantities.
- [x] Cancel draft or confirmed orders with a recorded reason; cancellation releases stock reservation.
- [x] Prevent editing non-draft orders and validate required-by dates.

- Date-wise customer orders.
- Price-list and discount application.
- Order amendments and cancellations.
- Packing by order number.
- Partial fulfilment and pending balances.
- Consolidated dispatch documents containing lines from multiple orders.
- Dispatch documents linked back to originating order lines.
- [x] Dispatch register with customer, transporter, vehicle, LR/bilty, line count and quantity.
- [x] Partial dispatch against a confirmed sales order with pending quantity tracking per order line.
- [x] Dispatch posting creates a stock Issue movement in the same database transaction.
- [x] Inventory reservations reduce by dispatched quantities; only outstanding confirmed quantities remain reserved.
- [x] Sequential dispatch document numbers by financial calendar year.
- [x] Validate that dispatch lines belong to the selected order and cannot exceed pending quantities.
- [x] Validate positive quantities and three-decimal precision.
- [x] Prevent duplicate order-line entries in a single dispatch.
- [x] Preserve item and party snapshots on dispatch documents.
- [x] Store dispatch date, transporter, vehicle, LR/bilty and notes.
- [x] Search dispatch register by dispatch number, party, LR and vehicle.
- Transport details and dispatch register.

**Acceptance:** one dispatch can fulfil multiple orders, and one order can be fulfilled by multiple dispatches without losing traceability or miscalculating pending quantities.

## Milestone 6 — Production planning foundation

- [x] Bill of Materials master with finished item and component snapshots.
- [x] BOM revisions, draft/active/superseded status and effective dates.
- [x] Component quantity-per-unit and scrap percentage.
- [x] Material requirement calculation for planned finished quantities.
- [x] Compare material requirements with on-hand stock less confirmed customer-order reservations.
- [x] Planned production orders with BOM revision snapshots and sequential document numbers.
- [x] Cancel planned production orders.
- [ ] Raw material reservation and issue against released production orders.
- [ ] Finished goods receipt and production close-out.
- [ ] Multi-level BOM explosion, routing, capacity and work-centre scheduling.

**Acceptance:** BOM revisions are traceable, planned component requirements calculate correctly, and planning does not change stock until production execution is implemented and tested.

## Milestone 7 — Production execution foundation

- [x] Release planned production orders.
- [x] Post partial raw-material issues against BOM component lines.
- [x] Validate issue quantities against remaining BOM requirements and available stock.
- [x] Link each material issue to an auditable stock movement and production order.
- [x] Post partial finished-goods receipts against issued material coverage.
- [x] Validate receipts against planned output and material-supported output.
- [x] Track production order status through Planned, Released, InProgress and Completed.
- [x] Production execution register and linked documents.
- [ ] Automatic material reservation at release and reservation release on cancellation.
- [ ] Scrap/by-product handling, rework and component returns.
- [ ] Multi-level BOM, routing, work centres and capacity scheduling.

**Acceptance:** Material issue and finished-goods receipt post stock movements atomically with production execution records, while preventing over-issue and unsupported finished-goods receipts.

## Milestone 8 — Returns, reports, and dashboard

- Sales returns and inspection disposition.
- Inventory and stock-ledger reports.
- [x] Customer-wise order history showing order date, status, line count, ordered quantity, dispatched quantity, pending quantity and net amount.
- [x] Export customer-wise order history to CSV.
- [x] Pending-order ageing register for confirmed and partially dispatched orders at least 15 days old, oldest first.
- [x] Display outstanding quantities and export the ageing report to CSV.
- [x] Dashboard roll-up of pending parties and oldest outstanding order, with refresh and CSV exports.
- Dispatch and purchase registers.
- PDF/Excel export and printing.
- Dashboard indicators.

**Acceptance:** report totals reconcile with source transactions and exported documents.

## Milestone 9 — Hardening and release

- Backup/restore testing.
- Migration and recovery testing.
- Installer and update strategy.
- Performance and usability checks.
- User acceptance testing on the target Windows computer.

**Acceptance:** a tested install/update/backup/restore cycle with no loss of business data.

## Working rule

Implement one milestone at a time. Do not mark a feature complete until its acceptance checks pass.