# AI Usage

## Tools used

- AI coding assistant (chat + in-editor agent) for:
  - reading the spec and mapping requirements to a compliance checklist,
  - exploring the existing codebase (API/controllers/handlers/repos/frontend screens),
  - drafting small fixes (route alignment, validation, UI preview),
  - drafting project docs (`README.md`, `DECISIONS.md`).

## Where AI was used

- **Spec compliance review:** generated an end-to-end checklist against the PDF/spec requirements (APIs, UI screens, money rules, receipt/idempotency/concurrency, Redis, deliverables).
- **Backend fixes:** identified and fixed spec mismatches:
  - aligned API routes to the exact spec paths (`/branches`, `/programs`, `/courses/{courseId}`, `/students`, `/students/{studentId}/payments`) and updated frontend config.
  - added strict server-side validation for `discountPercent` max 2 decimal places.
- **Frontend fixes:**
  - updated admission fee summary to show course-wise fee/discount/payable preview before save (matching backend rounding/distribution).
  - added explicit Admin/Cashier role selector in UI (no password) while keeping branch selection for cashier.
- **Docs:** prepared run instructions and decision notes.

## Where AI was wrong / risky and how it was caught

- **Route prefix mismatch was easy to miss:** AI initially treated `/api/*` as acceptable, but the spec listed exact paths without `/api`. Caught by comparing controller `[Route]` attributes and frontend endpoint config against the spec's endpoint list.
- **Discount decimal rule:** frontend validated max 2 decimals, but backend only rounded. Caught by tracing the admission handler validation and fixing it to reject >2-decimal values.
- **Admission preview ambiguity:** the preview showed totals but not per-course discount/payable before save. Caught by checking the spec line “discount % → Save-এ course-wise fee/discount/payable দেখাবে” and the actual UI rendering.
- **Folder/deliverable naming:** AI-generated code often uses convenient names (`backend`/`frontend`) that differed from spec deliverable names (`backend/`/`frontend`, root docs). Caught by checking the submission checklist; root docs/docker-compose were added and the naming difference documented.

## Manual verification performed

- Reviewed controller routes, payment/reversal handlers, receipt counter SQL, enrollment row-lock query, daily-collection date-range logic, and frontend API calls.
- Searched frontend for hardcoded `/api/` paths after route change.
- Did not run full end-to-end runtime tests in this pass (DB/Redis/services were not started here); build/runtime verification should be done with `dotnet run` + `npm run dev` against Postgres/Redis.
