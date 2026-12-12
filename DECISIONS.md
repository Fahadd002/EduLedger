# DECISIONS

## Scope / assumptions

- The spec requires 9 named APIs plus self-designed payment-reversal and daily-collection APIs. I implemented them with the exact required paths (no `/api` prefix): `/branches`, `/programs`, `/courses/{courseId}`, `/students`, `/students/{studentId}/payments`.
- Folder naming: spec asked for `backend/` and `frontend/`; this repo uses `backend/` and `frontend/` to avoid breaking the existing solution structure.
- No authentication/authorization exists (per spec). The UI separates **Admin** and **Cashier** modes with a top-bar role selector (no password). Cashier selects the active branch from the top bar; the selected branch is stored in `sessionStorage` (tab-scoped) and sent as `receivingBranchId` for payments.

## Money and discount

- All money is stored/calculated as integer BDT (`long`).
- `discountPercent` is validated as 0–100 with at most 2 decimal places (frontend + backend validation).
- Total discount = `round(totalFee * discountPercent / 100, 0, MidpointRounding.AwayFromZero)` (whole taka, `.5` rounds up).
- **Course-wise discount distribution (spec ambiguity):** the total discount is computed on total fee, then distributed across selected courses proportionally by course fee using whole-taka rounding; any rounding remainder is adjusted across courses so `sum(course discounts) == totalDiscount` and no course discount exceeds its fee / becomes negative. Per-course payable = `unitFee - discountAmount`. This keeps totals exact and makes the admission preview/course snapshot consistent.

## Fee snapshot

- Enrollment stores fee snapshot: `CourseNameSnapshot`, `UnitFee`, `DiscountAmount`, `PayableAmount`, plus enrollment totals (`TotalFee`, `TotalDiscount`, `TotalPayable`, `DiscountPercent`).
- `PATCH /courses/{courseId}` updates only the live course fee. Existing enrollments/due are never recalculated from current course fees.

## Payments, due, and reversals

- A student can pay in multiple installments to any branch. The payment is recorded against the selected receiving branch.
- `due = totalPayable - sum(non-reversed payments)`.
- Over-due payments are rejected with HTTP 422.
- Payments are append-only (no edit/delete). Mistakes are reversed via `POST /payments/{paymentId}/reversal` with a required reason.
- A payment can be reversed only once; repeated reverse returns 409. Reversed receipt numbers are never reused.

## Receipt numbering

- Receipt number is 10 chars: `DDD` (branch number, zero-padded) + `DDDDDDD` (per-branch sequence) = 10 digits, branch-identifiable and sequential per branch.
- Sequence allocation uses a PostgreSQL atomic upsert (`INSERT ... ON CONFLICT ... RETURNING`) on a per-branch counter row inside the same DB transaction as the payment insert. This prevents gaps/duplicates under concurrency and does not permanently consume a number on a rolled-back transaction.
- `payments.ReceiptNumber` has a unique DB constraint as a final guard.

## Concurrency and idempotency

- Payment/reversal requests require an `Idempotency-Key` UUID header.
- Backend stores idempotency records/responses in PostgreSQL (same transaction as the business write). Reusing the same key returns the stored response; reusing a key for a different operation returns 409.
- A Redis idempotency response cache (24h) and short Redis lock are used for fast duplicate handling across instances.
- Same-student payment/reversal operations are serialized: Redis per-student lock (best-effort) + PostgreSQL serializable transaction; due is recalculated from DB inside the transaction. Different students proceed in parallel.
- Why not raw `SELECT ... FOR UPDATE` SQL: the codebase was refactored to avoid explicit SQL and use EF/Repository methods; serializable transactions provide DB-level conflict protection while Redis lock reduces contention. (Trade-off: serializable conflicts may require retry under very high contention; FOR UPDATE would also be valid.)
- Frontend disables submit buttons and reuses the same idempotency key until a successful response.

## Daily collection / timezone

- All timestamps are stored as UTC `DateTimeOffset`.
- "Day" means Asia/Dhaka (UTC+6) regardless of server timezone (`App:TimeZone`, default `Asia/Dhaka`).
- Daily collection report (`GET /branches/{branchId}/collections?date=YYYY-MM-DD`): payments are counted by `receivedAt` in the branch's local day; reversals are counted by `reversedAt` in the local day and attributed to the original payment's receiving branch. Historical reports are not mutated.
- `receivedAt` (and reversal time if supplied) cannot be in the future.

## Redis usage

- Redis is required and used for: branch list cache, program/course-fee cache, idempotency response cache, idempotency lock, per-student lock.
- Redis is **not** the source of truth for receipts, due, payment/reversal state, or fee snapshots; PostgreSQL is authoritative.
- On Redis outage, cache reads fall back to PostgreSQL and lock/cache writes are best-effort/logged; financial correctness still relies on PostgreSQL transactions, row locks, unique constraints, and idempotency records.

## Production changes I would make

- Add real authentication/authorization (JWT + role/branch claims) and audit fields for cashier identity.
- Add DB migrations on startup policy appropriate for environment, structured observability, and stronger request validation/error contracts.
- Add integration tests for concurrency/idempotency/receipt gaps and a load test script.
- Add a branch due report endpoint (bonus) and pagination/filters for large datasets.
- Harden deployment (Dockerfiles for app services, secrets management, TLS, backups, rate limiting).
