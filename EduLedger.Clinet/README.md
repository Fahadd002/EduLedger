# EduLedger Client

Next.js dashboard for `EduLedger.Server`, using Axios and the centralized API routes in `src/lib/api/config.ts`.

## Run

```bash
npm install
npm run dev
```

The API base URL defaults to `http://localhost:8080`. Override it in `.env.local` if needed:

```dotenv
NEXT_PUBLIC_API_BASE_URL=http://localhost:8080
```

## Dashboard

- Overview: `/dashboard/overview`
- Branch and program setup, including course fee updates: `/dashboard/setup`
- Program and current course fee list: `/dashboard/programs`
- Student admission: `/dashboard/admission`
- Search students and view balances: `/dashboard/students`
- Student fee snapshots, payment collection, and reversal history: `/dashboard/students/{studentId}`
- Branch daily collection report: `/dashboard/collections`

No login or cookies are used. The receiving branch selection is stored in `sessionStorage` for the current browser tab. Payment and reversal requests include idempotency keys.
