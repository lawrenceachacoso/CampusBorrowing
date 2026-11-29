# Campus Equipment Borrowing System — Laboratory Activity 4

A .NET 8 Avalonia desktop application for laboratory staff to manage students and equipment, issue and return equipment, check out multiple items atomically, inspect borrowing histories, and search borrowing records. PostgreSQL is the operational database.

## Requirements

- .NET 8 SDK
- PostgreSQL 16 (or a compatible PostgreSQL release)
- `dotnet-ef` 8.x for migration commands; the project was developed with 8.0.11

## Get started

From the repository root:

```bash
dotnet restore
dotnet build
```

Create a PostgreSQL database and role for the app using your local PostgreSQL administration workflow. Do not put the password in this repository. Store the connection string as a .NET user secret for the Desktop project:

```bash
dotnet user-secrets set "ConnectionStrings:CampusBorrowing" "Host=localhost;Port=5432;Database=campusborrowing;Username=campus_app;Password=YOUR_LOCAL_PASSWORD" --project src/Desktop/CampusBorrowing.Desktop.csproj
```

Replace `YOUR_LOCAL_PASSWORD` locally. The command writes to the user-secrets store for this machine, not to a project file. Do not paste the real value into chat or commit it.

Apply the checked-in migrations:

```bash
dotnet ef database update --project src/Infrastructure/CampusBorrowing.Infrastructure.csproj
```

Start the app:

```bash
dotnet run --project src/Desktop/CampusBorrowing.Desktop.csproj
```

At startup, the app applies pending migrations and inserts starter records only when the database is empty. It does not reseed or overwrite a populated database.

## Architecture and data safety

The dependency path is Avalonia View → ViewModel → Application service → repository interface → EF Core infrastructure → PostgreSQL. Views and ViewModels do not issue SQL, manage connections, or run migrations.

Infrastructure registers `IDbContextFactory<CampusBorrowingDbContext>`. Each repository operation creates and disposes a short-lived context, so concurrent asynchronous reads and writes do not share a tracked context. Read-only history and search queries use `AsNoTracking()` and execute asynchronously.

Checkout rechecks eligibility, active-loan count, item existence, and availability inside one database transaction. It locks the student and requested equipment rows in a consistent order. All borrowing rows and availability changes commit together. PostgreSQL adds foreign keys, normalized unique identity indexes, an active-equipment partial unique index, and a return-date check constraint. Failures during commit are reported as an unknown outcome; the app does not claim rollback or retry automatically.

## Main workflows

- **Equipment**: view catalog, optionally show available items only, select a student, and borrow one item or tick at least two items for an atomic checkout.
- **Active Borrowings**: review current loans and record returns.
- **Students**: register, update descriptive details, search, and change borrowing eligibility.
- **Manage Equipment**: register and update descriptive details while availability and history remain controlled by borrowing workflows.
- **Histories & Search**: view active and returned history by student or equipment; search by student name, student number, or equipment name; filter by status; sort by checkout or expected-return date in either direction.

Each database-backed screen distinguishes loading, no results, and database errors and provides refresh actions.

## Migrations

```bash
dotnet ef migrations list --project src/Infrastructure/CampusBorrowing.Infrastructure.csproj
dotnet ef migrations add MigrationName --project src/Infrastructure/CampusBorrowing.Infrastructure.csproj
dotnet ef database update --project src/Infrastructure/CampusBorrowing.Infrastructure.csproj
```

The checked-in PostgreSQL migrations are under `src/Infrastructure/Migrations/`. Use a disposable database when checking a clean rebuild because dropping a database removes its data.

## Documentation and evidence

- [Laboratory Activity 5 API setup and contract](README_Lab5.md)
- [Lab 5 traceability and test record](docs/Lab5_Traceability.md)
- [Laboratory Activity 6 test setup and run guide](README_Lab6.md)
- [Lab 6 traceability and execution record](docs/Lab6_Traceability_and_Execution.md)
- [Laboratory Activity 4 use-case catalog and adapted suite](docs/Lab4_Use_Case_Catalog_and_Suite.md)
- [Use-case diagram](docs/Lab4_Use_Case_Diagram.md)
- [Traceability and evidence plan](docs/Lab4_Traceability_and_Evidence.md)
- [Screenshot evidence appendix](docs/Lab4_Evidence_Appendix.md)
- [Submission checklist and screenshot guide](docs/Lab4_Submission_Checklist.md)
- [Lab 3 documentation](README_Lab3_section.md)

Manual database evidence and observed results still need to be recorded from the student's PostgreSQL installation. Do not describe a scenario as verified until it has been run and read back from a fresh database connection.
