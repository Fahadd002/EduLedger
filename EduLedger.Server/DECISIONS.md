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

Payment and reversal requests require an `Idempotency-Key` UUID. Completed responses are stored in PostgreSQL by the idempotency key. Reusing the same key returns the stored response; using the same key for another operation returns 409 Conflict. The database record is part of the same transaction as the payment or reversal.

## Receipt Numbers

Receipt numbering uses the per-branch atomic counter row. Receipt allocation and payment insertion share a PostgreSQL transaction. A failed or rolled-back transaction does not consume a permanent counter number. The resulting 10-character receipt is `<3-digit branch number><7-digit sequence>`, and the database has a unique receipt constraint.

## Timezone and Reports

Database timestamps are UTC `DateTimeOffset` values. Daily collection queries use the configured `App:TimeZone`, defaulting to Asia/Dhaka, to calculate local-day boundaries. A payment is counted by `ReceivedAt`; a reversal is counted by `ReversedAt` and remains attributed to the original payment's receiving branch.

## Redis

Redis is a required distributed cache. Application handlers depend on the `ICacheService` port in Application; Infrastructure implements it with one `RedisCacheService` and one shared StackExchange.Redis connection. The API composition root reads `Redis:ConnectionString` (normally from `Redis__ConnectionString`); PostgreSQL uses `ConnectionStrings:DefaultConnection` (normally from `ConnectionStrings__DefaultConnection`). For local development, the API loads `.env` from the backend directory without overriding variables already set by the process.

- **`GET /api/branches`:** cache the complete branch list as JSON for 10 minutes. `POST /api/branches` removes the key. Branches are low-churn reference data used by admission and payment screens.
- **`GET /api/programs`:** cache programs, courses, and current fees as JSON for 5 minutes. `POST /api/programs` and `PATCH /api/courses/{courseId}` remove the key. These reads include joins and are shared across application instances.
- **Payment/reversal idempotency:** cache completed responses in Redis for 24 hours, keyed by operation and a SHA-256 digest of the client idempotency key. A short-lived Redis lock prevents simultaneous work for the same key. PostgreSQL still records the idempotency key and response in the payment/reversal transaction; it remains authoritative if Redis expires, evicts, or restarts.
- **Payment/reversal serialization:** acquire a Redis per-student lock with a 10-second lease before processing. PostgreSQL enrollment-row locks remain authoritative, and due is recalculated from PostgreSQL while the row is locked in the same transaction. The Redis lock reduces cross-instance contention; its expiry is not relied on for financial correctness.
- **Student reads:** do not cache `GET /api/students` or `GET /api/students/{studentId}`. Balances and payment/reversal history change frequently and are authoritative financial data.
- **Daily collections:** do not cache reports. Reversals are reported on their reversal date, and payment rows can reflect reversal status; avoiding report caching removes date-specific invalidation complexity.
- **Authoritative financial data:** receipt counters, payment/reversal records, enrollment fee snapshots, and due calculations remain in PostgreSQL. Redis is never the source of truth for these values. No branch-due-report endpoint currently exists, so it has no cache key.
- **Redis outage behavior:** branch/program reads fall back to PostgreSQL, cache writes/invalidation are logged and best-effort, and payment/reversal correctness continues to rely on PostgreSQL idempotency and row locks if a Redis lock cannot be acquired because Redis is unavailable.
