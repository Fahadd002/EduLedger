# EduLedger Backend Decisions

## Roles

The system has no authentication or authorization. The UI will use separate Admin and Cashier sections, with a branch selector on payment screens. The backend intentionally does not infer a role or cashier identity. For production, add JWT authentication and role-based authorization for branch and administrative operations.

The selected cashier branch will be stored in React state and `sessionStorage`, not `localStorage`. `sessionStorage` survives refreshes but keeps the branch choice isolated to a browser tab/session, preventing one tab from changing another tab's cashier branch. It is not security; the selected branch is still submitted with the payment request and the backend will validate it.

## Money and Rounding

- All money is stored and calculated as integer BDT.
- `discountPercent` accepts 0 to 100 with at most two decimal places.
- Total discount is calculated as `totalFee * discountPercent / 100` and rounded with `MidpointRounding.AwayFromZero`.
- Course-level snapshots and discounts are adjusted so their sum matches the enrollment totals.

## Fee Snapshot

Enrollment creation stores `CourseNameSnapshot`, `UnitFee`, `DiscountAmount`, and `PayableAmount`. Later course-fee updates only affect the live course and new admissions. Existing admissions and due calculations remain unchanged.

## Concurrency

Payment and reversal operations run in PostgreSQL transactions. The latest enrollment row is locked with `SELECT ... FOR UPDATE`, so payment and reversal operations for the same student are serialized while different students remain independent. PostgreSQL is the source of truth across multiple application instances.

## Idempotency

Payment and reversal requests support an `Idempotency-Key` header. Completed responses are stored in PostgreSQL by the idempotency key. Reusing the same key returns the stored response; using the same key for another operation returns 409 Conflict. The database record is part of the same transaction as the payment or reversal.

## Receipt Numbers

Receipt numbering uses the per-branch atomic counter row. Receipt allocation and payment insertion share a PostgreSQL transaction. A failed or rolled-back transaction does not consume a permanent counter number. The resulting 10-character receipt is `<3-digit branch number><7-digit sequence>`, and the database has a unique receipt constraint.

## Timezone and Reports

Database timestamps are UTC `DateTimeOffset` values. Daily collection queries use Asia/Dhaka (`UTC+06:00`) day boundaries. A payment is counted by `ReceivedAt`; a reversal is counted by `ReversedAt` and remains attributed to the original payment's receiving branch.

## Redis

Redis is not used as an application lock or audit store. PostgreSQL row locks provide the required same-student serialization and are reliable across multiple instances. Redis can later cache rarely changing branch/program reads or hold short-lived UI/rate-limit state, but audit, counters, and idempotency records remain in PostgreSQL.
