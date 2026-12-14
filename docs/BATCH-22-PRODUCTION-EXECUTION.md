# Batch 22 — Production Execution

## Delivered scope

- Added production execution documents and component lines, each linked to a production order and the corresponding stock movement.
- Added release transition for planned production orders.
- Added partial raw-material issue documents with BOM component validation.
- Material issue quantities are capped at the remaining BOM requirement for the full planned production quantity.
- Material issue checks active item status, current on-hand balance, confirmed customer-order reservations and requested quantities.
- Every material issue posts an Issue stock movement and its linked production execution document in one database transaction.
- Added partial finished-goods receipt against released/in-progress production orders.
- Finished-goods receipts are capped by remaining planned output and the maximum output supported by the quantities of all issued BOM components.
- Every finished-goods receipt posts a Receipt stock movement and its linked execution document in one database transaction.
- Production order status progresses Planned → Released → InProgress → Completed.
- Added execution register and Production Execution window.
- Added unit tests for material-supported output quantity, scrap allowance, rounding and invalid inputs.

## Safety and scope boundaries

- A production order must be released before material can be issued or finished goods received.
- Material issues cannot include items outside the order's BOM.
- Cumulative issues cannot exceed the BOM requirement for the planned order quantity.
- Issue quantities cannot exceed on-hand stock less outstanding confirmed customer-order reservations.
- Finished goods cannot be received in excess of the planned order quantity or the output supported by issued components.
- Stock movement and production execution document are committed together.
- Posted execution documents are not editable or deletable in this batch.
- No automatic reservation is created at release. This batch checks availability at the time of issue.
- No scrap return, by-product, rework, alternate BOM substitution, multi-level BOM, routing or work-centre capacity scheduling is included.
- Production completion is based on full planned finished-goods receipt; unused issued components remain in stock movement history and are not automatically returned.

## Validation

- Automated tests cover material-supported production output calculations.
- Windows CI must pass restore, build, tests, publish and package before this batch is considered verified.
