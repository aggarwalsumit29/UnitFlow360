# UnitFlow360

UnitFlow360 is a Windows desktop application for managing day-to-day operations of a manufacturing and trading unit, with a focus on inventory, procurement, customer orders, packing, dispatch, and reporting.

## Initial operating model

- One user operating the application on one Windows computer.
- Offline-first: normal operations do not require an internet connection.
- Local SQLite database stored separately from the application installation.
- Windows desktop interface built with C# and WPF on .NET 10 LTS.
- PDF/Excel exports, Windows printing, and local backup/restore.

## Planned modules

1. Dashboard
2. Master Management
3. Inventory
4. Procurement
5. Order Management
6. Packing
7. Dispatch
8. Returns
9. Reports & Analytics
10. Administration & Security
11. Manufacturing (BOM, production planning, material issue/return, finished-goods receipt and controlled close-out)

## Key workflow requirements

- Orders can be fulfilled partially; outstanding quantities remain pending.
- A single dispatch document can contain quantities from multiple customer orders.
- One customer order can be fulfilled across multiple dispatch documents.
- Every dispatch line must retain a reference to its originating order line.
- Posting a dispatch must update stock and order balances as one transaction.
- Posted documents are corrected through cancellation/reversal, not silent deletion.
- Stock movement history is retained in a ledger.

## Technology

- C#
- WPF
- .NET 10 LTS
- Entity Framework Core
- SQLite

## Repository structure

The solution will be organized into separate application, domain/core, infrastructure, and test projects. The initial implementation will be deliberately incremental; the full business workflow will not be considered complete until its acceptance checks pass.

## Status

**Release 1.0 integration and validation in progress.** The approved release scope includes order management, inventory, procurement and manufacturing. The final integration branch is reconciling cumulative feature work with the current stable main branch; Windows CI, migration checks and full workflow acceptance are release gates. A successful feature-branch build is not, by itself, a final release.

See [Architecture](docs/ARCHITECTURE.md) and [Development Plan](docs/DEVELOPMENT_PLAN.md).

## Data and privacy

Do not commit real customer/supplier records, production databases, backups, credentials, API keys, or other confidential business information. This repository is public.
See [Release 1.0 Candidate Notes](docs/RELEASE-1.0-CANDIDATE-NOTES.md) for included scope, validation evidence and remaining workstation acceptance.

## Windows package and business data

The self-contained Windows x64 ZIP includes the application and optional per-user install helpers.

1. Extract the complete ZIP package.
2. Run `Install-UnitFlow360.cmd` to copy the application into the current Windows user's Programs folder and create a Start Menu shortcut, or run `UnitFlow360.App.exe` directly from the extracted folder.
3. Use **Backup / Restore** in the application to create a verified database backup. Keep a copy on a separate drive or external storage.
4. Run `Uninstall-UnitFlow360.cmd` to remove the application files. This deliberately preserves the database, logs and backups.

Business data is stored separately from the application:
`%LOCALAPPDATA%\UnitFlow360\unitflow360.db`

Logs and automatic pre-restore safety copies are also stored under `%LOCALAPPDATA%\UnitFlow360`.
