# Laboratory Activity 4 — Traceability and Evidence Record

The matrix links each acceptance scenario to the feature and its evidence location. Leave **Observed** blank until that scenario is run against PostgreSQL and checked with a fresh database connection. A build verifies compilation only; it does not verify database behavior.

| Acceptance | Use case / rules | Implementation location | Manual evidence to capture | Observed |
|---|---|---|---|---|
| A01 | UC-01; BR-05–07, 10, 18–19 | Equipment catalog in `MainViewModel` / `CatalogQueryService` | UI catalog and matching DB readback; empty/error states | |
| A02 | UC-02; BR-10, 18–19 | Available-only query and filter in Equipment page | Available-only UI and DB readback; empty/error states | |
| A03 | UC-03; BR-08–11, 14–16, 18–19 | `BorrowEquipmentService`, `EfBorrowingRepository` | Successful and rejected borrows; fresh DB readback and restart | |
| A04 | UC-04; BR-14, 18–19 | Active borrowing query | Active list, empty/error state, DB readback | |
| A05 | UC-05; BR-10, 13–16, 18–19 | `ReturnEquipmentService`, `EfBorrowingRepository` | Return UI, returned row/date, item availability, repeat rejection, restart | |
| A06 | UC-06; BR-08–12, 15–16, 18–19 | `CheckOutMultipleService`, transactional `EfBorrowingRepository`, equipment tick boxes | Two-item success; each rejection; at-limit; forced failure; conflict; DB readback | |
| A07 | UC-07; BR-14, 18–19 | `GetStudentHistoryAsync`, `BorrowingHistoryViewModel` | Two different students, active/returned/empty histories, refresh/error state | |
| A08 | UC-08; BR-14, 18–19 | `GetEquipmentHistoryAsync`, `BorrowingHistoryViewModel` | Two different items, active/returned/empty histories, refresh/error state | |
| A09 | UC-09; BR-17–19 | `SearchAsync` and server-side `EfBorrowingRepository.SearchAsync` | Three search fields; status options; both sort fields and directions; combined/reset/no-match/error | |
| A12 | UC-12; BR-01–02, 16, 18–19 | `StudentManagementService`, `EfStudentRepository` | New eligible student; blank and normalized duplicate rejection; DB readback/restart | |
| A13 | UC-13; BR-01, 03, 16, 18–19 | Student update workflow | Same ID/history after edits; duplicate/blank rejection; DB readback | |
| A14 | UC-14; BR-04, 08, 18–19 | Student eligibility workflow | Restrict with active loan; reject new borrow; allow return; permit again | |
| A15 | UC-15; BR-05–06, 10, 16, 18–19 | `EquipmentManagementService`, `EfEquipmentRepository` | New available item; blank/normalized duplicate rejection; DB readback/restart | |
| A16 | UC-16; BR-05, 07, 10, 14, 16, 18–19 | Equipment update workflow | Edit on-loan details; prove availability and history remain; duplicate/blank rejection | |

## Environment and build record

- Student-reported build before the UC-07–09 implementation: **succeeded** on the student's Linux Mint machine (output supplied in chat).
- Workspace build after the implementation: **succeeded** with `dotnet build --no-restore -m:1` (all four projects, zero warnings and errors).
- PostgreSQL connection, application startup, query behavior, empty/error UI, transaction failure/conflict cases, and restart readback: **not yet verified in this workspace**. These require the student's local PostgreSQL/user-secrets environment.

## Record each manual scenario

For each test, record setup, action, expected result, observed result, screenshot path, and fresh-connection database readback. Do not include credentials in screenshots or this document.

| Date | Case/scenario | Setup and action | Expected | Observed | UI evidence | DB evidence |
|---|---|---|---|---|---|---|
| | | | | | | |

## Architecture evidence

- Views bind to ViewModels; ViewModels call application services; services use application repository interfaces; EF repositories own database access.
- `IDbContextFactory` gives each repository call its own short-lived context. History and search calls are asynchronous and no-tracking.
- Query membership/order are evaluated in PostgreSQL. Search uses case-insensitive partial matching across student name, institutional number, and equipment name. Sorting always uses borrowing ID ascending as a stable tie-breaker.
- Checkout revalidates inside one transaction and locks shared rows; PostgreSQL constraints protect uniqueness and active-item integrity. A lost commit acknowledgement yields `UnknownOutcome`, with no automatic retry.
