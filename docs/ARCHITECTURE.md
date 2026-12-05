# UnitFlow360 Architecture

## 1. Initial deployment

The first release is a single-user Windows desktop application running on one computer. It must work offline for normal business operations.

## 2. Technology decisions

| Area | Decision |
|---|---|
| Language | C# |
| Desktop UI | WPF |
| Runtime | .NET 10 LTS |
| Data access | Entity Framework Core |
| Initial database | SQLite |
| Deployment | Windows installer / packaged application |
| Reports | PDF and Excel export |
| Printing | Windows printing |

## 3. Logical layers

- **App / Presentation:** WPF windows, screens, navigation, and user interaction.
- **Application:** use cases, validation, and orchestration of business workflows.
- **Domain / Core:** business entities, rules, document states, and calculations.
- **Infrastructure:** EF Core, SQLite, file storage, printing/export adapters, and backups.

The UI must not contain database or core business rules. Business operations should be callable from application services so they can later be reused by another interface.

## 4. Database and data location

- SQLite is appropriate for the initial single-computer, single-user arrangement.
- The live database must be stored in a dedicated application-data directory, not inside the installation folder or source repository.
- Enable SQLite foreign-key enforcement.
- Use database transactions for operations that affect multiple records.
- Use EF Core migrations for controlled schema changes.
- Use a safe SQLite-aware backup process and verify backups before treating them as successful.
- Never commit a live database or backup to this public repository.

## 5. Inventory and document integrity

- Stock changes must be recorded through a stock ledger.
- Posted documents should not be silently edited or deleted.
- Corrections should use controlled cancellation/reversal records.
- Dispatch posting must update stock and fulfilled order quantities atomically.
- Dispatch lines must reference their source sales-order lines.
- Partial fulfilment must preserve the unfulfilled balance.

## 6. Future multi-user path

Do not share the SQLite database file across multiple computers over a network. If multi-user operation is required later, introduce an application API and migrate the database to a server database such as PostgreSQL. Keep business rules independent of WPF and SQLite-specific code to make this transition manageable.

## 7. Security and public repository rules

- Do not store passwords, tokens, credentials, personal customer data, supplier records, or operational exports in Git.
- Use local configuration for machine-specific settings.
- Add role-based access only when the operational model requires it; the first release is designed for one operator.
- Keep audit history for important administrative and stock actions.

## 8. Reliability requirements

- Automatic and manual backups.
- Restore procedure with integrity checks.
- Database schema migration tests.
- Transaction and partial-dispatch tests.
- Installer updates must not overwrite user data.