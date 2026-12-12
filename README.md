# EduLedger

EduLedger is a student fee and due ledger with a .NET 10 API, Next.js frontend, PostgreSQL, and Redis.

## Run manually

Requirements: .NET 10 SDK, Node.js 20.9 or later with npm, PostgreSQL, and Redis. Install the EF Core CLI if you do not already have it:

```powershell
dotnet tool install --global dotnet-ef --version 10.0.12
```

Start PostgreSQL and Redis locally. Configure the API in `backend\.env`:

```powershell
Copy-Item backend\.env.example backend\.env
```

Edit `backend\.env` and set the PostgreSQL password in `ConnectionStrings__DefaultConnection`. The example expects PostgreSQL at `localhost:5432` and Redis at `localhost:6379`.

From the repository root, apply the database migrations:

```powershell
dotnet ef database update --project "backend\src\EduLedger.Infrastructure\EduLedger.Infrastructure.csproj" --startup-project "backend\src\EduLedger.API\EduLedger.API.csproj"
```

Run the API in one terminal:

```powershell
dotnet run --project "backend\src\EduLedger.API\EduLedger.API.csproj"
```

Run the frontend in a second terminal:

```powershell
Set-Location frontend
npm ci
npm run dev
```

Open the dashboard at `http://localhost:3000` and the API's Swagger page at `http://localhost:8080/swagger`. The frontend defaults to the API URL above; set `NEXT_PUBLIC_API_BASE_URL` in `frontend\.env.local` to override it.

## Run with Docker Compose

Requirements: Docker Desktop with Compose. From the repository root, create a local environment file:

```powershell
Copy-Item .env.example .env
```

Edit `.env` and replace both occurrences of `replace_with_a_strong_password` with the same password. Do not commit `.env`.

For a new database, start PostgreSQL and Redis first, then apply the migrations once. This step requires the .NET 10 SDK and `dotnet-ef` 10.0.12. The Compose ports exposed to the host are `5433` for PostgreSQL and `6380` for Redis:

```powershell
docker compose up -d --wait postgres redis
$env:ConnectionStrings__DefaultConnection = 'Host=localhost;Port=5433;Database=fee_ledger;Username=postgres;Password=YOUR_POSTGRES_PASSWORD'
$env:Redis__ConnectionString = 'localhost:6380'
dotnet ef database update --project "backend\src\EduLedger.Infrastructure\EduLedger.Infrastructure.csproj" --startup-project "backend\src\EduLedger.API\EduLedger.API.csproj"
Remove-Item Env:ConnectionStrings__DefaultConnection
Remove-Item Env:Redis__ConnectionString
```

Replace `YOUR_POSTGRES_PASSWORD` with the password set in `.env`. The migration adds the initial setup records defined by `SeedData`. Skip this migration step when the database has already been initialized.

Start the API and infrastructure:

```powershell
docker compose pull api
docker compose up -d
```

Compose pulls `fahadpramanik/eduledger-api:latest` from Docker Hub and starts the API, PostgreSQL, and Redis. The API is available at `http://localhost:8080`.

Useful commands:

```powershell
docker compose ps
docker compose logs -f api
docker compose down
```

`docker compose down` preserves database data. Avoid `docker compose down -v` unless you intend to delete the database volume.

## Publish an updated API image

Sign in to Docker Hub, then build and push the image from the repository root:

```cmd
docker login
docker buildx build --push -t fahadpramanik/eduledger-api:latest -f backend\src\EduLedger.API\Dockerfile backend
```

After publishing, pull the updated image and restart the API:

```cmd
docker compose pull api
docker compose up -d api
```

## Tests

Run backend tests:

```cmd
dotnet test "backend\EduLedger.slnx"
```

## Main API endpoints

- `POST /branches` — create a branch
- `GET /branches` — list branches
- `POST /programs` — create a program with courses
- `GET /programs` — list programs and courses
- `PATCH /courses/{courseId}` — update a course fee
- `POST /students` — create a student admission
- `GET /students?name=&mobile=` — list/search students
- `GET /students/{studentId}` — get student details and payment history
- `POST /students/{studentId}/payments` — collect a payment
- `POST /payments/{paymentId}/reversal` — reverse a payment
- `GET /branches/{branchId}/collections?date=YYYY-MM-DD` — get a daily collection report

## Notes

- All amounts are whole BDT values.
- Existing enrollments retain their fee snapshots when course fees change.
- Payments and reversals require an `Idempotency-Key` header.
- The default UI role selection is not authentication.
