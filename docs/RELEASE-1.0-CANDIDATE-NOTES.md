# UnitFlow360 Release 1.0 — Candidate Notes

**Status:** Release candidate under integration and Windows acceptance testing. This is not yet the final production release.

## Included scope

UnitFlow360 Release 1.0 brings the approved business workflow into one offline-first, single-user Windows desktop application:

- Customer and supplier masters, items, categories, units and price lists.
- Customer orders, partial fulfilment, packing, dispatch documents and dispatch status tracking.
- Inventory opening stock, receipts, issues, adjustments, stock ledger, reservations, quarantine/release, physical stocktake and replenishment indicators.
- Procurement requests, supplier quotations, purchase orders, partial goods receipts, supplier returns and replacement tracking.
- Manufacturing BOMs, production planning, production orders, partial material issues, partial finished-goods receipts, unused material returns and controlled production close-out.
- Order, inventory, procurement and production registers/reports with supported CSV/Excel exports and Windows printing.
- Local SQLite database, application logs, validated database backup and restore, and per-user Windows install/uninstall helpers.

## Installation

1. Download and extract the complete Windows x64 ZIP.
2. Run `Install-UnitFlow360.cmd` for a per-user installation, or run `UnitFlow360.App.exe` directly from the extracted folder.
3. Start UnitFlow360 from the Start Menu shortcut or executable.
4. Use the in-app **Backup / Restore** screen to create a verified backup. Keep a copy on a separate drive or external storage.

The database is stored separately from the application under:

`%LOCALAPPDATA%\UnitFlow360\unitflow360.db`

The uninstall helper removes application files and the shortcut but deliberately preserves the database, logs and backups.

## Validation evidence

Integration revision `59ba372a` passed:
- Windows Release build.
- 152 automated tests, with 0 failures.
- EF Core model snapshot check; the generated diagnostic migration was empty.
- Clean-database migrations.
- SQLite backup/restore, corrupt backup rejection and pre-restore rollback tests.
- Self-contained Windows x64 publish and ZIP packaging.

Windows validation on integration revision `f7014caa` also passed the packaged-executable smoke test: the published app started in first-run mode, applied migrations and created `%LOCALAPPDATA%\\UnitFlow360\\unitflow360.db`. The package includes the corrected per-user installer and uninstall helper.

## Known warning

The .NET SDK reports `NETSDK1236` during single-file publish for two Roslyn BuildHost configuration files (`.deps.json` and `.runtimeconfig.json`). Build, tests and packaging pass; packaged runtime verification remains a gate.

## Acceptance still required

- Windows 10/11 workstation validation.
- Offline startup and real first-run installation.
- Upgrade of a copied existing database.
- Backup to external storage and restore from that backup.
- Full order -> stock/procurement or production -> packing -> dispatch -> returns -> reports workflow.
- Final package checksum and release notes.

## Operating model and exclusions

This release is for one user on one Windows computer, offline-first with local SQLite. Cloud, multi-user/network deployment, accounting/Tally replacement, GST filing, payroll/HR and advanced MES/capacity scheduling are outside the frozen Release 1.0 scope.
