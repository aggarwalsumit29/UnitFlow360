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
- [x] Searchable stock movement register with document, item, reference and notes search.
- [x] Filter stock movement register by movement type and inclusive date range.
- [x] Export filtered stock movement register to UTF-8 CSV.
- [x] Prevent stock issues and downward adjustments from creating negative on-hand balances.
- [x] On-hand, reserved, and available quantities (confirmed customer orders reserve stock; dispatch release remains pending).
- [x] Separate quarantine balance report; quarantined returns do not inflate usable on-hand stock.
- [x] Validated quarantine release into usable inventory with transaction-safe movement posting and audit trail.
- [x] Reorder and low-stock indicators.

**Acceptance:** every stock change is traceable and ledger balances reconcile with current stock.

## Milestone 4 — Procurement

- [x] Purchase order register and draft purchase order entry.
- [ ] Purchase requests and supplier quotations.
- [ ] Quotation comparison.
- [x] Confirmed purchase orders with supplier and item snapshots.
- [x] Partial goods receipts with accepted/rejected quantities.
- [x] Accepted goods post stock receipts in the same database transaction as the GRN.
- [x] Supplier returns and replacement tracking (supplier return posting, return register, replacement PO linkage and receipt-status reconciliation).
- [x] Purchase history, pending quantities, and purchase order CSV export.
- [x] Goods receipt register and CSV export.
- [x] Procurement dashboard: open and overdue purchase orders, pending quantity/value, current-month order value and accepted/rejected receipts.
- [x] Supplier purchase summary with order count, quantities, ordered value, last order date, search and date-range filters.
- [x] Item-wise purchase history with ordered/accepted/rejected/pending quantities, average cost and last cost.
- [x] Overdue purchase order report with pending lines, quantity, value and days overdue.
- [x] Calendar-year monthly purchase and receipt summary with all 12 months represented.
- [x] CSV exports for supplier, item, overdue and monthly procurement reports.
- [x] Supplier return register and pending replacement reports with CSV exports.
- [x] Procurement reports count only posted goods receipts and exclude draft/cancelled purchase orders from purchasing summaries.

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

## Milestone 6 — Returns, reports, and dashboard

- [x] Customer returns and inspection disposition: dispatch-linked returns, cumulative partial-return controls, five inspection outcomes, restock-only usable stock posting, return register and disposition CSV summary.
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

## Milestone 7 — Hardening and release

- Backup/restore testing.
- Migration and recovery testing.
- Installer and update strategy.
- Performance and usability checks.
- User acceptance testing on the target Windows computer.

**Acceptance:** a tested install/update/backup/restore cycle with no loss of business data.

## Working rule

Implement one milestone at a time. Do not mark a feature complete until its acceptance checks pass.

## Batch 3 — Supplier returns and replacements (implementation complete; final hardening in progress)

Implemented on `development/supplier-returns-batch-3`:
- Supplier return records linked to original posted goods-receipt lines.
- Accepted-quantity limits, supplier matching, duplicate-line and over-return validation.
- Atomic supplier-return posting with a stock issue movement.
- Negative on-hand stock protection before posting a return.
- Replacement purchase-order linkage restricted to the original supplier and confirmed purchase orders.
- Replacement purchase orders validated to cover the returned item quantities, including quantities already allocated to other linked returns.
- Replacement status initialized from posted receipt progress and updated for ordered, partially received and fully received states.
- Supplier return register and returnable quantity queries.
- WPF supplier-return entry, eligible receipt-line and register screens.
- Replacement receipt status reconciliation for ordered, partially received and fully received quantities.
- EF Core migration and model snapshot aligned; temporary diagnostic generated an empty migration.
- Automated workflow tests cover stock reduction, return limits, supplier matching, replacement PO coverage and posted-only procurement analytics.
- Windows CI restore, build, test, publish and packaging passed; 75/75 tests passed and Windows x64 package generated.

Integrated Release 1.0 validation:
- Windows CI on integration revision `f7014caa` passed restore, Release build, **152/152 tests**, EF model snapshot validation (empty diagnostic migration), self-contained Windows x64 publish and ZIP packaging. The published executable smoke test also passed and created the LocalAppData database.
- Automated tests now cover production material returns/close-out, SQLite backup/restore, restore rollback on migration failure, and clean-database migrations.
- The NETSDK1236 warning remains for Roslyn BuildHost `.deps.json` and `.runtimeconfig.json` files during single-file publish; runtime verification is still required.
- Complete Windows 10/11 user-acceptance testing, including offline startup, install/upgrade, backup/restore and real business workflows, remains outstanding.


## Release 1.0 scope freeze and integration gate (14 December 2026)

The approved Release 1.0 scope includes complete order management, inventory, procurement **and manufacturing**. Manufacturing is not deferred to a later release. The operating model is Windows desktop, single user, offline-first, local SQLite.

The integration branch is `integration/release-1.0-final`, created from current `main` to preserve the stable branch. The cumulative candidate `development/production-execution-batch-22` is retained as a source branch; it is not safe to merge directly because it diverges from current main and duplicates supplier-return models already present on main.

Release gate sequence:
1. [x] Reconcile the cumulative candidate with current main, preserve main-only work and consolidate supplier-return entities/tables/migrations.
2. [x] Implement production material returns and controlled close-out against the existing production execution model.
3. [x] Reconcile EF migrations and model snapshot; verify clean-database migrations and backup/restore recovery in automated tests.
4. [x] Run Windows CI (restore, build, 152 tests, self-contained x64 publish and package) on integration revision `59ba372a`.
5. [ ] Validate offline clean install, existing database upgrade, backup/restore and complete order-to-dispatch and production workflows on Windows 10/11.
6. [ ] Preserve stable build/database backups; prepare final release notes and package checksum. Final merge/release requires explicit user approval.

Do not mark any item complete solely because code exists or CI passes. Do not expand the frozen scope. Record each newly found gap against an approved requirement or defer it explicitly.
