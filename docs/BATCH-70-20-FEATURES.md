# Batch 70 — Procurement Analytics (20 Features)

This batch adds a dedicated reports workspace opened from Procurement. It is read-only and uses existing purchase order and goods receipt records; no database migration is required.

## Delivered features

1. Procurement reports window connected to the procurement workspace.
2. Dashboard as-of date selection.
3. Open purchase order count.
4. Overdue purchase order count.
5. Total pending procurement quantity.
6. Total pending procurement value at PO line unit cost.
7. Current calendar-month ordered value.
8. Current calendar-month accepted receipt quantity.
9. Current calendar-month rejected receipt quantity.
10. Supplier purchase summary.
11. Supplier order count.
12. Supplier ordered, accepted and pending quantities.
13. Supplier ordered value and last order date.
14. Supplier code/name search.
15. Supplier summary date-range filtering.
16. Item-wise purchase history.
17. Item ordered, accepted, rejected and pending quantities.
18. Item weighted average unit cost and last recorded unit cost/date.
19. Overdue PO detail with pending lines, quantity, value and days overdue.
20. Calendar-year monthly summary with all 12 months, plus CSV export for supplier, item, overdue and monthly reports.

## Calculation rules

- Pending quantity is ordered quantity minus accepted quantity; rejected quantity remains outstanding because it has not entered stock.
- Pending value uses pending quantity multiplied by the purchase order line's stored unit cost.
- Overdue means expected date is earlier than the selected as-of date and the PO still has pending quantity.
- Monthly ordered value is grouped by purchase order date; accepted/rejected quantities are grouped by goods receipt date.
- Reports preserve historical supplier/item descriptions stored on purchase documents.

## Manual checks

- Open Procurement → Reports and verify all dashboard cards load.
- Change the as-of date and confirm overdue and month-to-date metrics recalculate.
- Filter supplier summary by supplier code/name and date range.
- Filter item history by item code/name and date range.
- Compare accepted/rejected quantities against the GRN register.
- Confirm overdue rows exclude fully received POs and show positive pending quantities only.
- Export each report to CSV and open it in Excel; verify headers, decimal precision and dates.
- Compare a supplier and item report against the underlying PO/GRN registers.

## Notes

This batch adds analytics only. Supplier quotations, quotation comparison, purchase requests, supplier returns and replacement tracking remain future procurement work.
