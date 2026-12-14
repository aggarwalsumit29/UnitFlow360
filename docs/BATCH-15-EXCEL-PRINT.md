# Batch 15 — Excel Export and Print Centre

## Included
- Export all six date-filtered Reports Centre datasets into one native XLSX workbook.
- Separate worksheets for Stock Movements, Customer Orders, Pending Orders, Purchase Orders, Goods Receipts, and Dispatch & Delivery.
- Dependency-free Open XML workbook writer using .NET ZIP and XML APIs; no additional NuGet dependency or internet connection is required.
- Print Current Report for the selected tab, including report heading, selected date range, generation timestamp, column headings and all loaded report rows.
- Existing individual CSV export actions remain available.

## Data safety
- Read-only reporting only; no schema changes or operational data writes.
- Workbook cells are written as text so identifiers and document numbers are preserved and spreadsheet formulas are not evaluated.
- Workbook contains the currently loaded rows under the selected date filters.
- Purchase order value is recorded order-line value, not supplier payments or profit. Customer order value is not cash received or profit.
- Printing uses the Windows print dialog; a physical printer or Microsoft Print to PDF can be selected if installed.

## Verification
Windows CI restore, build, tests, x64 publish and packaging are required. Runtime acceptance must verify that the workbook opens in Excel/LibreOffice, all six worksheets and row counts match the on-screen reports, CSV remains intact, and print output includes every loaded row.

This branch is stacked on Batch 14 PR #16 and must not be merged before PR #16 and all earlier dependencies.
