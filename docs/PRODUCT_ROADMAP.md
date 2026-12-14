# UnitFlow360 Product Roadmap

## Release 1.0 — frozen product scope

**Release 1.0 is the complete offline Windows operations application for order management, inventory, procurement and manufacturing.** Manufacturing is part of Release 1.0, not a later release.

Operating model:
- Windows 10/11 desktop application.
- One user on one computer.
- Offline-first; routine business workflows do not require internet.
- Local SQLite database stored separately from application installation.
- Self-contained Windows x64 delivery, with clear backup and restore.
- No cloud or multi-user requirement in this release.

## Product promise

Customer order -> stock availability -> purchase or production requirement -> procurement / production -> finished stock -> packing -> dispatch -> returns -> reports.

The application must keep ordered, available, reserved, purchased, received, issued, produced, packed, dispatched, returned and pending quantities traceable.

## Release 1.0 modules and acceptance

### 1. Foundation and master data
- WPF desktop application on .NET 10, EF Core and SQLite.
- Centralized application-data location, migrations, logs and friendly error handling.
- Items, categories, parties/customers, suppliers, units, stock locations, transporters and party price lists/discounts.
- Offline first-run, single-instance operation and data stored outside installation directory.
- Backup, restore, migration/recovery and update strategy.

**Acceptance:** clean install starts offline; database is not stored in install folder; backup restores on a clean installation and preserves transactions.

### 2. Inventory
- Opening stock, receipts, issues and adjustments.
- Item-wise ledger and running balances.
- On-hand, reserved and available quantities.
- Negative-stock protection and low-stock indicators.
- Quarantine balances and controlled release.
- Traceable stock movements from source transactions.

**Acceptance:** ledger, reservations and on-hand quantities reconcile; every posted movement has a source; failed transactions roll back fully.

### 3. Customer orders, packing and dispatch
- Party/date-wise orders with price and discount snapshots.
- Draft, confirmed, partially fulfilled, completed and cancelled states.
- Packing against order number; partial packing and pending quantities.
- Dispatch against one or more orders where supported.
- Transporter, vehicle and LR/bilty details.
- Customer order history and pending-order ageing.
- Printable order, packing and dispatch documents.

**Acceptance:** partial fulfilment leaves correct pending balances; no over-dispatch; stock and reservations post atomically; all dispatch lines link to their originating order lines.

### 4. Procurement
- Purchase requests and supplier quotations/comparison.
- Purchase orders and pending quantities.
- Partial goods receipts with accepted/rejected quantities.
- Atomic receipt posting.
- Supplier returns and replacement tracking.
- Supplier/item purchase history and procurement reports.

**Acceptance:** only posted accepted quantities enter usable stock; returns reduce stock only through a posted, receipt-linked return; cumulative limits are enforced.

### 5. Returns
- Customer returns linked to original dispatch lines.
- Inspection outcomes including restock, quarantine, repair and reject/scrap where implemented.
- Supplier returns linked to original goods receipt lines.
- Cumulative partial-return limits and auditable stock movements.

**Acceptance:** over-returns are blocked; inspection disposition controls usable stock; return postings are atomic and traceable.

### 6. Manufacturing
- Finished goods and bill of materials (BOM).
- BOM component quantities, units, revisions and scrap/yield allowance where supported.
- Production planning and production orders.
- Material availability checks and controlled production release.
- Partial raw-material issues.
- Partial finished-goods receipts constrained by planned output and material support.
- Return of unused issued materials to stores.
- Controlled production close-out with consumed, returned and produced quantity reconciliation.

**Acceptance:** production cannot issue non-BOM materials or exceed valid available quantities; finished receipts cannot exceed planned/material-supported output; material returns cannot exceed net issued quantities; all stock movements and production documents post atomically.

### 7. Reports, dashboard and print centre
- Order, packing, dispatch and return registers.
- Stock balances and item ledger.
- Purchase order, GRN, supplier and item purchase reports.
- Production order, material issue/return and finished receipt registers.
- Pending-order ageing and stock requirement summaries.
- CSV/Excel/PDF exports where implemented, print preview and Windows printing.

**Acceptance:** totals reconcile to source transactions; filters and exports use the same scope; printed reports are readable.

### 8. Release hardening and Windows delivery
- Fresh Windows x64 restore/build/test/publish pipeline.
- Clean-install and upgrade validation on Windows 10/11.
- Offline launch and real workflow acceptance.
- Backup/restore against a copied database.
- Data-location, logs, recovery guidance, release notes and package checksum.
- Preserve previous stable build and database backup before replacement.

**Acceptance:** all critical end-to-end workflows pass on Windows; no unresolved critical/high data-integrity defects; a clean install and backup/restore cycle succeeds.

## Explicit exclusions from Release 1.0

Unless separately approved, defer cloud, multi-user/network deployment, accounting/Tally replacement, GST filing, payroll/HR, advanced MES/capacity scheduling, machine maintenance, job-work/subcontracting, and unrelated modules.

## Integration and release rules

- The user's approved scope is frozen: do not add unrelated features.
- Integrate existing work in dependency order; do not merge stacked PRs independently if a later PR already contains their commits.
- Reconcile duplicate domain models and migrations before combining branches.
- Preserve current main and the last known working package until the integrated candidate is validated.
- CI success is necessary but is not equivalent to Windows user acceptance.
- Do not publish or call Release 1.0 complete until the acceptance criteria above pass.
- Do not merge the final integration PR or publish a final release without the user's explicit approval.

## Current verified development evidence (14 December 2026)

- Candidate branch: `development/production-execution-batch-22`, head `a9463768`.
- Candidate Windows CI run 49293362950 passed restore, build, EF snapshot diagnostic, 137 automated tests and Windows x64 ZIP packaging.
- CI reported a NETSDK1236 single-file warning for Roslyn BuildHost configuration files; packaged runtime behaviour still requires Windows validation.
- The candidate is 184 commits ahead and 10 commits behind current `main`; GitHub reports the PR as not mergeable. It must be reconciled on a clean integration branch.
- Current main and candidate use different supplier-return entity/table models. These must be consolidated into one supported workflow and migration path.
- Production material returns and controlled close-out are still required before the manufacturing scope is complete.
- CI results do not prove backup/restore, offline operation or end-to-end Windows acceptance.
