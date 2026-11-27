# Laboratory Activity 5 — API integration

Lab 5 adds an ASP.NET Core API to the Lab 4 Campus Borrowing application. PostgreSQL and the existing domain/application/infrastructure remain server-side; Avalonia calls the versioned HTTP API at `http://localhost:5080/`.

## Local setup

Prerequisites: .NET 8 SDK and PostgreSQL 16. From the repository root, configure the API's local user-secrets store with the same local database connection already used by Lab 4. Do not commit credentials.

```bash
dotnet user-secrets set "ConnectionStrings:CampusBorrowing" "<your local PostgreSQL connection string>" --project src/Api/CampusBorrowing.Api.csproj
dotnet restore
dotnet build
```

Start the API and desktop in separate terminals:

```bash
dotnet run --project src/Api/CampusBorrowing.Api.csproj
dotnet run --project src/Desktop/CampusBorrowing.Desktop.csproj
```

The API applies existing migrations and seeds only an empty database. The desktop reads its API address from `src/Desktop/appsettings.json`; it contains no database connection. The API is independently testable with `curl` while the desktop is closed.

## API

All routes are under `/api/v1`; dates use `YYYY-MM-DD`. `GET /openapi/v1.json` returns the machine-readable API description; `GET /health` checks the host.

| API | Method and route |
|---|---|
| API-01 | `GET /api/v1/equipment?available=true` |
| API-02 | `GET /api/v1/students?search=...` |
| API-03 | `GET /api/v1/students/{id}` |
| API-04 | `POST /api/v1/students` |
| API-05 | `PUT /api/v1/students/{id}` |
| API-06 | `PATCH /api/v1/students/{id}/eligibility` |
| API-07 | `GET /api/v1/equipment/{id}` |
| API-08 | `POST /api/v1/equipment` |
| API-09 | `PUT /api/v1/equipment/{id}` |
| API-10 | `POST /api/v1/borrowings` |
| API-11 | `POST /api/v1/checkout-requests` |
| API-12 | `POST /api/v1/borrowings/{id}/return` |
| API-13 | `GET /api/v1/borrowings/{id}` |
| API-14 | `GET /api/v1/borrowings?search=&status=All&sort=borrowedDate&direction=asc` |
| API-15 | `GET /api/v1/students/{id}/borrowings` |
| API-16 | `GET /api/v1/equipment/{id}/borrowings` |

Errors use JSON `{ "code": "...", "message": "..." }`. Lists return JSON arrays, including `[]` for empty results. The API delegates writes to the existing application services and repositories; atomic checkout remains one server-side transaction. The Desktop registers HTTP-backed implementations of the repository interfaces and no longer references the Infrastructure project.

## Verification

The acceptance scenarios are T01–T08 in the supplied Lab 5 API and Acceptance Reference. Start with an expendable database and record the initial state, actual request/response, fresh database readback after mutations, and the observed result. Never label an unrun case as passed. The current code has not been exercised end-to-end against the student's PostgreSQL instance; see `docs/Lab5_Traceability.md`.

## Lab 4 context

The prior Lab 4 README and screenshot evidence remain in the repository. Lab 5 extends that system; `README.md` is the Lab 4 project overview and this file documents the API extension.
