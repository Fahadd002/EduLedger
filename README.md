# EduLedger — Student Fee & Due Ledger

A Student Fee & Due Ledger system (backend: .NET 8+ API, frontend: Next.js/React 18+, PostgreSQL, Redis).

> Folder note: the spec requested `backend/` and `frontend/` folders. This repo uses `EduLedger.Server/` (backend) and `EduLedger.Clinet/` (frontend).

## Prerequisites

- .NET SDK 10.0 (project targets `net10.0`) / compatible .NET 8+ tooling
- Node.js 20+ and npm
- Docker (for PostgreSQL + Redis) or local PostgreSQL/Redis installs

## 1) Start PostgreSQL + Redis

From repo root:

```bash
docker compose up -d
```

This starts:
- PostgreSQL on `localhost:5432` (db/user/password as configured in `docker-compose.yml`)
- Redis on `localhost:6379`

## 2) Configure environment

### Backend (`EduLedger.Server/.env`)

Copy the example and set your local values (`.env` is gitignored; do not commit real secrets):

```bash
cd EduLedger.Server
copy .env.example .env
```

`EduLedger.Server/.env.example`:

```env
ASPNETCORE_URLS=http://localhost:8080
ASPNETCORE_ENVIRONMENT=Development
ConnectionStrings__DefaultConnection=Host=localhost;Port=5432;Database=fee_ledger;Username=postgres;Password=<your-password>
Redis__ConnectionString=localhost:6379
App__TimeZone=Asia/Dhaka
```

Set the password to match your local PostgreSQL/Docker Compose configuration. Environment variables can override these values (e.g. `ConnectionStrings__DefaultConnection`, `Redis__ConnectionString`, `ASPNETCORE_URLS`).

### Frontend (`EduLedger.Clinet/.env.local`)

```env
NEXT_PUBLIC_API_BASE_URL=http://localhost:8080
```

The frontend defaults to `http://localhost:8080` if the variable is not set.

## 3) Run the backend

```bash
cd EduLedger.Server/src/EduLedger.API
dotnet restore
dotnet ef database update --project ../EduLedger.Infrastructure/EduLedger.Infrastructure.csproj --startup-project ./EduLedger.API.csproj
dotnet run
```

Backend runs at: `http://localhost:8080`

Swagger (development): `http://localhost:8080/swagger`

## 4) Run the frontend

```bash
cd EduLedger.Clinet
npm install
npm run dev
```

Frontend runs at: `http://localhost:3000`

## 5) Run tests

Backend tests (from `EduLedger.Server`):

```bash
cd EduLedger.Server
dotnet test
```

Frontend lint/check:

```bash
cd EduLedger.Clinet
npm run check
```

## Main API endpoints

- `POST /branches` — create branch
- `GET /branches` — list branches
- `POST /programs` — create program with courses
- `GET /programs` — list programs/courses/current fees
- `PATCH /courses/{courseId}` — update course fee
- `POST /students` — create admission (enrollment + fee snapshot)
- `GET /students?name=&mobile=` — list/search students with due
- `GET /students/{studentId}` — student details (snapshot, payments, reversals)
- `POST /students/{studentId}/payments` — collect payment (requires `Idempotency-Key` header)
- `POST /payments/{paymentId}/reversal` — reverse payment (requires `Idempotency-Key` header)
- `GET /branches/{branchId}/collections?date=YYYY-MM-DD` — daily collection report (Asia/Dhaka day)

## UI screens

- Setup (Admin): create branches, create programs/courses, update course fee
- Admission (Cashier): admit student, select program/courses, discount %, course-wise fee/discount/payable preview
- Students (Cashier): search/list students with payable/paid/due
- Student Details (Cashier): course-wise snapshot, totals, payment history, reversal history, take payment, reverse payment
- Daily Collection (Cashier): branch + date report

Role selection (Admin/Cashier) is UI-only (no password), as required. Cashier selects active branch from the top bar.

## Notes

- All money is whole BDT (`long` integers).
- Discount: 0–100, max 2 decimals; rounded to whole taka (`.5` rounds up).
- Course fee changes do not affect existing enrollments (snapshots).
- Payment/reversal is idempotent (`Idempotency-Key` UUID) and concurrency-safe (DB transaction + row lock + Redis best-effort lock).
- Receipt numbers are 10 digits, branch-identifiable, sequential per branch, never reused.
- Daily collection uses Asia/Dhaka day boundaries.
