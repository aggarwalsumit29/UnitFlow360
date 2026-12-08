# UnitFlow360 Product Roadmap

## Product direction (confirmed 8 December 2026)

UnitFlow360 is intended to serve both:
1. Order and inventory management.
2. Manufacturing management.

Initial commercial deployment:
- Windows desktop application.
- Single user on one computer.
- Offline-first operation; daily business workflows must not require internet access.
- Local SQLite database and local application data.
- No cloud or multi-user dependency in the first release.

Architecture should remain modular so that networking, additional users, integrations, or cloud services can be considered later without making them first-release requirements.

## Product promise

Help a small manufacturing unit manage the complete operational flow:

Customer order -> stock availability -> purchase or production requirement -> procurement / production -> finished stock -> packing -> dispatch -> returns -> reports.

The core outcome is reliable visibility of ordered, available, reserved, produced, purchased, packed, dispatched, returned, and pending quantities.

## Product principles

- Correct quantities and traceable transactions take priority over decorative dashboards.
- Every posted stock change must have a source transaction and an auditable ledger movement.
- Partial fulfilment must preserve outstanding balances.
- Critical multi-step operations must be atomic: either all related records and stock movements post, or none do.
- Drafts may be edited; posted/approved transactions require controlled reversal or correction rather than silent rewriting.
- Offline operation is a release requirement.
- Do not mark a feature complete until its acceptance checks and automated tests pass.
- Do not claim full ERP, accounting, or GST capability until those modules are actually implemented and validated.

## Release 1 — Core Order, Inventory and Procurement

### A. Application and data foundation
- Windows WPF desktop application on .NET 10.
- Local SQLite database, EF Core migrations and centralized data path.
- Logging, friendly errors and database integrity checks.
- Offline startup and operation.
- Backup and restore, migration recovery, installer and update strategy.
- Clear first-run setup and data-location visibility.

Acceptance:
- Install and run on a supported Windows 10/11 computer without internet.
- Database remains outside the installation folder.
- Backup can be restored on a clean installation without losing business transactions.

### B. Master data
- Items and categories.
- Parties/customers.
- Suppliers.
- Units of measure.
- Warehouses / stock locations (single location can be used initially).
- Transporters.
- Party price lists and discounts.
- Active/inactive status, search, validation and controlled editing.

Acceptance:
- Transactions cannot be saved with invalid or inactive master references.
- Existing transaction snapshots remain accurate if a master record changes later.

### C. Inventory
- Opening stock.
- Stock receipts and issues.
- Item-wise stock ledger and running balance.
- On-hand, reserved and available quantities.
- Negative-stock protection.
- Low-stock and reorder indicators.
- Stock adjustments with reasons and traceability.
- Inventory balance and ledger reports.

Acceptance:
- Ledger totals reconcile with on-hand quantities.
- Reservations, dispatches, receipts, returns and production movements update stock exactly once.

### D. Customer orders and fulfilment — highest priority
- Party-wise and date-wise order entry.
- Draft, confirmed, partially dispatched, completed and cancelled statuses.
- Party price-list and discount application.
- Order-wise item and quantity details.
- Packing against order number.
- Partial packing and partial dispatch.
- Pending quantity at order-line and order level.
- Consolidated dispatch document for multiple orders where operationally needed.
- Dispatch register with transporter, vehicle, LR/bilty and notes.
- Customer-wise order history.
- Pending order ageing and overdue alerts.
- Stock reservation and release rules.
- Printable order, packing and dispatch documents.

Acceptance:
- One order can be fulfilled by multiple dispatches.
- One dispatch can include multiple orders where permitted.
- No line can be dispatched beyond its pending quantity.
- Completed/cancelled orders do not remain in pending balances.
- Stock and reservation changes post atomically with dispatch.

### E. Procurement
- Purchase requests and approval.
- Supplier quotations against requests.
- Multiple supplier quotations and item-wise rates.
- Tax, freight, other charges, validity, lead time and payment terms.
- Landed-cost and delivery-time comparison.
- Quote selection and purchase order creation.
- Purchase order register and pending quantities.
- Partial goods receipt with accepted/rejected quantities.
- Atomic stock receipt posting.
- Supplier returns and replacement tracking.
- Supplier purchase history and performance reports.

Acceptance:
- Quotation selection and PO creation cannot leave inconsistent partial records.
- Accepted quantities increase stock only when GRN is posted.
- Rejected quantities do not enter usable stock.
- Supplier returns reduce stock only through a posted return transaction.

### F. Returns
- Customer/party material returns against original dispatches.
- Returned quantity validation against dispatched less previously returned quantity.
- Inspection disposition: restock, quarantine, repair, reject/scrap.
- Stock movement based on approved disposition.
- Supplier returns and replacement tracking.

Acceptance:
- Over-returns are blocked.
- Returned goods do not automatically become usable stock until inspection/disposition rules allow it.
- Every return links to its original dispatch or purchase receipt.

### G. Reports, dashboard and print centre
- Order register and pending-order ageing.
- Party-wise order history.
- Stock balance and item ledger.
- Purchase order and GRN registers.
- Supplier and item purchase history.
- Dispatch and return registers.
- Stock requirement summary: outstanding demand less available stock.
- PDF/Excel/CSV export as appropriate.
- Print preview and print layouts.
- Exception-focused dashboard: overdue orders, items short in stock, pending packing, overdue POs and returns awaiting inspection.

Acceptance:
- Report totals reconcile with source transactions.
- Filters and exports reflect the same selected date/status/party scope.
- Printouts are readable and suitable for routine office use.

## Release 2 — Manufacturing Management

### H. Product structure and BOM
- Finished goods and semi-finished goods.
- Multi-level bill of materials.
- Component quantities and units.
- BOM versions/effective dates.
- Scrap/yield allowance where required.

### I. Production planning and work orders
- Production demand from confirmed customer orders and replenishment.
- Work order creation and status tracking.
- Planned start/due dates and production quantities.
- Material availability check.
- Work-in-progress visibility.
- Partial production completion.

### J. Material issue and finished goods
- Reserve/issue raw materials to work orders.
- Record actual material consumption.
- Return unused material to stores.
- Receive finished and semi-finished goods.
- Record production loss, scrap and by-products.
- Atomic stock ledger posting.

### K. Quality and costing
- Incoming material inspection.
- In-process and finished-goods inspection.
- Accepted, rejected, rework and quarantine disposition.
- Basic actual production cost: material consumption and defined additional costs.
- Variance between planned and actual consumption/cost.
- Batch/lot traceability if required by target industry.

Acceptance:
- Production cannot consume more available material than permitted by the configured rules.
- Finished goods are added only after a production receipt is posted.
- Material consumption, scrap and output reconcile to the work order.

## Release 3 — Advanced capabilities (not first-release blockers)
- Barcode labels and scanning workflows.
- Advanced stock valuation and multi-warehouse transfers.
- Batch, serial and expiry tracking for applicable industries.
- Machine/work-centre capacity and maintenance.
- Job-work / subcontracting.
- Advanced supplier and production analytics.
- Optional integrations and multi-user/network deployment.
- Optional cloud access and remote reporting.

## Explicit first-release exclusions

Unless separately approved and scoped, the first release is not:
- A complete accounting ledger or Tally replacement.
- A GST filing/compliance product.
- A payroll or HR system.
- A cloud-hosted or multi-user application.
- A full machine-maintenance or advanced MES platform.

These may be future integrations or separate modules.

## Current implementation snapshot (8 December 2026)

Based on the repository development plan and Batch 2 PR:
- Foundation technology selected: C#, WPF, .NET 10, EF Core and SQLite.
- Inventory ledger, stock balance, negative-stock protection, reservations and reorder indicators are marked complete in the plan.
- Sales order register, draft order creation/editing, confirmation/cancellation, partial dispatch, dispatch register and stock posting are marked complete in the plan.
- Procurement register, purchase orders, partial GRNs, atomic receipt posting and several procurement reports are marked complete in the plan.
- Batch 2 PR #4 adds purchase-request draft editing, supplier quotations, quotation comparison, atomic quotation-to-PO conversion and party material returns.
- Latest PR validation run #193 passed build, automated tests and Windows x64 packaging. This is CI evidence, not a substitute for end-user acceptance testing.
- PR #4 remains open/draft and has not been merged as of this snapshot.

## Batch accounting — do not infer feature counts

A 30-feature batch and a later 15-feature delivery were discussed in earlier work. The exact original 30-item procurement list and the precise split between the delivered and remaining items have not yet been reliably reconciled. Do not claim that 15 specific items remain until the original list is recovered and matched against code/tests.

The separate Batch 68 work covered dashboard indicators, pending-order reporting and customer ageing. Do not confuse that batch with procurement Batch 2.

## Recommended next implementation order

1. Reconcile and document the exact Batch 2 feature ledger against the original agreed list, PR #4, code and tests.
2. Finish the core customer fulfilment workflow: order-wise packing, date/party order workflow, pending balances and consolidated stock requirement summary.
3. Complete returns with inspection disposition and supplier returns/replacements.
4. Complete PDF/Excel/print centre and operational reports.
5. Complete backup/restore, migration recovery, installer/update and offline acceptance tests.
6. Build Release 2 BOM, production planning, work orders, material issue, finished-goods receipt, quality and costing.

## Working rule

Continue delivering coherent feature batches. Keep each batch on a development branch, build and test it in CI, and provide a Windows package for user testing. Keep the original working build and database backed up before replacement. Do not merge a pull request without explicit user approval.