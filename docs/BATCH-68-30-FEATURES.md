# 30-Feature Batch — Operations Dashboard

This batch adds an initial management dashboard without changing stock, order, or dispatch posting rules.

## Delivered in this batch

1. Active item count.
2. Out-of-stock item count.
3. Reorder-required item count.
4. Active customer count.
5. Active supplier count.
6. Draft sales order count.
7. Open confirmed order count.
8. Partially dispatched order count.
9. Overdue order count based on required-by date.
10. Open orders at least 15 days old.
11. Dispatch documents created this month.
12. Dispatch line count this month (count, not mixed-unit quantity).
13. Pending order list on the dashboard.
14. Order number in pending list.
15. Order date in pending list.
16. Customer name in pending list.
17. Order status in pending list.
18. Number of pending lines per order.
19. Age in days per pending order.
20. Required-by date included in pending-order CSV export.
21. Customer-wise pending summary.
22. Open order count per customer.
23. Pending line count per customer.
24. Oldest pending order date per customer.
25. Oldest pending order age per customer.
26. Oldest-first ordering for pending orders and customer ageing.
27. Exclude draft, cancelled, and completed orders from pending summaries.
28. Dashboard refresh action.
29. Export pending-order list to UTF-8 CSV.
30. Export customer-wise pending summary to UTF-8 CSV.

## Manual test checklist

- Create a draft order and confirm it increases only the draft count.
- Confirm an order and verify it appears as open.
- Partially dispatch an order and verify it remains open with pending lines.
- Fully dispatch an order and verify it disappears from pending lists.
- Set a required-by date in the past and verify overdue count.
- Verify orders 15 days old appear in the ageing KPI.
- Add and remove stock and verify out-of-stock/reorder counts.
- Export both CSV reports and check the saved columns and values.
- Refresh after changing data and verify all dashboard values update.

## Scope notes

- Quantities across different units of measure are not combined into a single misleading total. Dashboard order and party summaries use pending line counts.
- Dashboard values are calculated from existing transaction records; this batch does not post or alter inventory, sales orders, or dispatch documents.
- This batch is implemented but remains subject to Windows build and user manual testing.
