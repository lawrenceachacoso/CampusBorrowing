# Laboratory Activity 6 — Automated verification

Lab 6 adds a PostgreSQL-backed xUnit project to the existing solution. Tests run the real ASP.NET Core request pipeline against a new disposable database per PostgreSQL test. The test data is fictional and uses the fixed calendar date **D = 2030-01-15**. Client transport scenarios use a controlled `HttpMessageHandler`; they prove client handling only, not server persistence.

## Linux Mint setup

1. Start PostgreSQL:

   ```bash
   sudo systemctl start postgresql
   pg_isready
   ```

2. Create a local-only role for the test databases. In the PostgreSQL prompt, enter:

   ```bash
   sudo -u postgres psql
   ```

   Then type these lines in `psql`:

   ```sql
   CREATE ROLE lab6_test_admin LOGIN CREATEDB;
   \password lab6_test_admin
   \q
   ```

   The test project creates databases named `campus_borrowing_lab6_test_<random-id>` and removes each one when the test finishes. It refuses non-local database hosts. The test host explicitly overrides the API connection string with its temporary database, even when local user-secrets exist. These tests do not connect to or clear the application database.

3. From the repository root, enter the test-role password without putting it in shell history and run the suite:

   ```bash
   read -rsp "Lab 6 test-role password: " PGPASS; echo
   export CAMPUSBORROWING_TEST_ADMIN="Host=localhost;Port=5432;Database=postgres;Username=lab6_test_admin;Password=${PGPASS}"
   unset PGPASS
   dotnet test tests/CampusBorrowing.Lab6.Tests/CampusBorrowing.Lab6.Tests.csproj
   unset CAMPUSBORROWING_TEST_ADMIN
   ```

4. After confirming no generated `campus_borrowing_lab6_test_*` databases remain, remove the local test role if you no longer need it:

   ```bash
   sudo -u postgres dropuser lab6_test_admin
   ```

The test role needs only `CREATEDB` so the harness can create and remove its uniquely named databases. Do not save the connection string in Git.

Without `CAMPUSBORROWING_TEST_ADMIN`, PostgreSQL tests are clearly reported as skipped. Three adapter tests can still run without PostgreSQL.

## Automated scenarios

`tests/CampusBorrowing.Lab6.Tests/UseCaseApiTests.cs` implements TC6-U01–U09. `ManagementApiTests.cs` implements TC6-U12–U16 and TC6-E01–E06. `RecoveryAndPersistenceTests.cs` implements TC6-E07a–E07c and TC6-E08.

Each API/database test creates its own local test database, applies the real migrations, resets a controlled S1–S4/E1–E7 fixture, and queries persisted state through fresh Npgsql connections. TC6-E04 injects a PostgreSQL trigger failure within a real transaction and checks rollback. TC6-E05 checks the active-item unique index directly. No EF InMemory or SQLite results are used for PostgreSQL claims.

## Manual acceptance checks

These are observation records, not UI automation.

For the API restart observation, use a development database with test data. Keep the API pointed at the same database across both launches.

1. Start the API and leave its terminal open:

   ```bash
   dotnet run --project src/Api/CampusBorrowing.Api.csproj
   ```

2. In another terminal, GET a borrowing record that you created for the test and copy its numeric ID from the URL/body.
3. In the API terminal, press `Ctrl+C` and wait for the process to stop.
4. Run the same API start command again.
5. Repeat the GET using the same ID:

   ```bash
   curl -i "http://localhost:5080/api/v1/borrowings/ID"
   ```

   Replace `ID` with the number. Record that the response is `200 OK` and the returned values match the first response and the PostgreSQL row. Capture both responses and the database readback.

### MA6-01 — Desktop responsiveness

1. Start the API in one terminal and wait for it to finish starting:

   ```bash
   dotnet run --project src/Api/CampusBorrowing.Api.csproj
   ```

2. In a second terminal, start the four-second local delay proxy:

   ```bash
   python3 tests/manual/delay-proxy.py
   ```

3. In a third terminal, start the desktop app through that proxy:

   ```bash
   Api__BaseUrl=http://localhost:5081/ dotnet run --project src/Desktop/CampusBorrowing.Desktop.csproj
   ```

4. Click **Refresh** in the desktop app. While it waits, try switching screens and observe whether the window still responds. During this check, use Refresh only; do not borrow or return equipment because the proxy forwards real requests to your API. Press `Ctrl+C` in the proxy terminal when finished with this delayed-response part.
5. Close the desktop app. Stop the API with `Ctrl+C`, then start the desktop app normally (without the `Api__BaseUrl` override). Click **Refresh** and record the unreachable-API message and whether the window stays responsive.
6. Start the API again and click **Refresh** to verify recovery. Save compact captures of the delayed state and the stopped/recovered API messages. Note any database change; the check should not create unintended writes.

### MA6-02 — Independent API and synchronization

1. Start the API without starting the desktop app. Open `http://localhost:5080/openapi/v1.json` and query the API from a separate terminal.
2. Change a harmless test record through the API, then open the desktop app and refresh the related list.
3. Confirm the desktop shows the API change.
4. Inspect the desktop project references and confirm it depends on the Application contracts and HTTP adapter, not Infrastructure or a direct `DbContext`.
5. Record the HTTP result, refreshed screen, and source-inspection result.

Record the actual outcomes and evidence paths in [`docs/Lab6_Traceability_and_Execution.md`](docs/Lab6_Traceability_and_Execution.md). An API process restart can be verified manually as allowed by TC6-E08; identify the observed stop/start steps and retrieval result there.
