# ITSD 81 Lab 4 - Submission checklist and screenshot guide

Working notes for the submission. Delete this file before submitting if you prefer. Nothing here is a credential.

## 0. Where things stand

| Item | Status |
|---|---|
| PostgreSQL, migrations, constraints, persistence (R2) | Done in code, evidence still to capture |
| UC-01 to UC-05 on PostgreSQL (R1) | Working, evidence still to capture |
| UC-06 multi-item checkout (R3) | Built, evidence still to capture |
| UC-12 to UC-16 student and equipment management (R4, R5) | Built, evidence still to capture |
| **UC-07, UC-08 histories and UC-09 search/filter/sort (R6)** | Implemented in source; run manual PostgreSQL checks and capture evidence |
| **README (Lab 4), use-case diagram, catalog, 14-case suite, traceability matrix (R8)** | Drafted in README and `docs/Lab4_*`; review and complete evidence |
| Architecture notes: context lifetime, transactions (R7) | Documented in README and traceability/evidence record |

UC-07 to UC-09 screens are now present. Do not mark their behaviors verified until tested against PostgreSQL.

## 1. What to submit (from section X of the activity)

Each pair member submits individually, and both names and student IDs go in a private comment.

1. **Source and migrations, with Git history**
   - Push the repo. `git log --oneline` should show many meaningful commits (earlier labs plus Lab 4).
   - Check that `src/Infrastructure/Migrations/` has the PostgreSQL migrations.
   - Check that no password or `env.json`-style secret is committed: `git grep -n "Password=" -- . ':!docs'` should print nothing.
2. **README** (still to write) with:
   - prerequisites (.NET 8 SDK, PostgreSQL 16)
   - install steps
   - secret-free configuration (user-secrets)
   - how to run the migrations
   - how the starter data is seeded (only when the database is empty)
   - how to run the app
   - a short note on the architecture, the DbContext lifetime (one short-lived context per operation via `IDbContextFactory`) and the transaction decisions (row locks plus a partial unique index)
   - keep the Lab 3 section (`README_Lab3_section.md`) as the earlier documentation
3. **Updated use-case diagram and catalog, the fourteen-case suite adapted from the supplied specification, and a brief use-case-to-acceptance evidence matrix** (still to write). The custodian is the primary actor.
4. **Concise evidence for Appendix C**: schema and migration evidence, success, rejection and safe-failure cases, expected versus observed, and restart readback (section 3 below).

## 2. Screenshot tips

- Save images in `docs/screenshots/lab4/`, named like `UC03_success_ui.png`, `UC03_success_db.png`.
- Each use case normally needs **two** pictures: the app (message and list) and the database readback.
- For the database readback, run `bash docs/db-readback.sh` (it asks for the password once).
- Make the terminal text and the status message readable. Crop to the relevant part.
- "Restart readback" means: close the app, reopen it (or query again), and show the data is still there.

## 3. Evidence to capture

### 3.1 Schema and migration (R2, 15%)

| Screenshot | Command | What it proves |
|---|---|---|
| `schema_tables.png` | `psql -h localhost -U campus_app -d campusborrowing -c '\dt'` | the tables exist |
| `schema_borrowings.png` | `... -c '\d "Borrowings"'` | primary key, foreign keys, `date` columns, check constraint, partial unique index `UX_Borrowings_ActiveEquipment` |
| `schema_students.png` | `... -c '\d "Students"'` | unique index on `StudentNumberKey` |
| `schema_equipment.png` | `... -c '\d "Equipment"'` | unique index on `IdentifierKey` |
| `migrations_list.png` | `dotnet ef migrations list --project src/Infrastructure/CampusBorrowing.Infrastructure.csproj` | the migrations are in the project |
| `clean_db_rebuild.png` | `dotnet ef database drop --force --project src/Infrastructure/CampusBorrowing.Infrastructure.csproj` then `dotnet ef database update --project src/Infrastructure/CampusBorrowing.Infrastructure.csproj` | the schema rebuilds on an empty database. **This deletes your test data**, so do it last. The app re-seeds the starter data on next start. |

### 3.2 Existing workflows, UC-01 to UC-05 (R1, 15%)

| Case | Show (UI) | Show (database) |
|---|---|---|
| UC-01 catalog | Equipment page with all items. Empty case: tick "Show available only" while nothing is available, and show "No equipment found." Error case: stop PostgreSQL (see 3.5), press Refresh, and show the error message. | readback matches the list |
| UC-02 available only | the filter on, with no unavailable items listed | the Equipment query matches |
| UC-03 single borrow | success message; then rejections: restricted student, unavailable item, over-limit (student with 3 active loans), return date today or earlier, missing student/date | success adds one Active row and the item becomes unavailable; each rejection adds no row |
| UC-04 active list | the Active Borrowings page; empty case "No active borrowings."; error case with PostgreSQL stopped | readback: returned rows are not shown |
| UC-05 return | return success; the same borrowing no longer in the list | the row has Status `Returned` and a `ReturnedAt` date, and the item is available again; repeat-return case: see note |

Note: after a return, the borrowing leaves the list, so a repeat return can't be clicked. Show the rejection another way, or describe it as covered by the service and repository code (`This borrowing has already been returned.`).

Restart readback for UC-03 and UC-05: close the app, reopen it, and show the same state.

### 3.3 Multi-item checkout, UC-06 (R3, 18%)

| Screenshot | Scenario | Expected |
|---|---|---|
| `UC06_success` | two available items for an eligible student | "Checked out 2 items", both rows Active, both items unavailable |
| `UC06_fewer_than_two` | one ticked item | "Select at least two items" and no change |
| `UC06_unavailable` | one unavailable item ticked | "<item> is not available" and no change |
| `UC06_invalid_date` | date today or earlier | "Expected return date must be later..." and no change |
| `UC06_ineligible` | restricted student | "not currently allowed to borrow" and no change |
| `UC06_over_limit` | 2 active loans + 2 more | limit message and no change |
| `UC06_at_limit` | 1 active loan + 2 more | success (exactly 3) |
| `UC06_forced_failure` | temporary check constraint on equipment 5 (see below) | "Nothing was saved", and both items still available with no Active rows |
| `UC06_conflict` | an Active loan inserted behind the app's back (see below) | the "data changed" message, nothing saved, lists refresh |

Duplicate items cannot be chosen on the screen (one tick box per item). Point to the service check `The same item was selected more than once.` as source evidence.

**Forced failure inside the transaction:**
```bash
psql -h localhost -U campus_app -d campusborrowing -c 'ALTER TABLE "Borrowings" ADD CONSTRAINT tmp_force_fail CHECK ("EquipmentId" <> 5) NOT VALID;'
# in the app: tick Soldering Iron (EQ-003) and Laptop 01 (EQ-005), check out, screenshot the message
bash docs/db-readback.sh      # screenshot: no new Active rows, both items still available
psql -h localhost -U campus_app -d campusborrowing -c 'ALTER TABLE "Borrowings" DROP CONSTRAINT tmp_force_fail;'
```

**Conflict (stale data):**
```bash
psql -h localhost -U campus_app -d campusborrowing -c 'INSERT INTO "Borrowings" ("StudentId","EquipmentId","BorrowDate","ExpectedReturnDate","Status") VALUES (1,3,CURRENT_DATE,CURRENT_DATE+3,'"'"'Active'"'"') RETURNING "Id";'
# in the app, WITHOUT pressing Refresh: tick item 3 plus another available item, check out, screenshot the message
bash docs/db-readback.sh
psql -h localhost -U campus_app -d campusborrowing -c 'DELETE FROM "Borrowings" WHERE "Id" = <the Id printed above>;'
```

### 3.4 Student and equipment management (R4 12%, R5 10%)

| Case | Success | Rejections | Database |
|---|---|---|---|
| UC-12 register student | new student, "eligible to borrow" | blank name; blank number; duplicate number with different case/spaces | exactly one new normalized-unique row; still there after restart |
| UC-13 update student | name changed, contact cleared | blank name; duplicate number | same `Id`; borrowing rows for that student unchanged |
| UC-14 eligibility | restrict a student with an active loan; return that loan successfully; permit again | borrow as restricted student rejected; permit twice gives "already permitted... no change" | flag persists; active loans not cancelled |
| UC-15 register equipment | new item, "It is available" | blank identifier; duplicate identifier with different case/spaces | one new available row with no Active borrowing |
| UC-16 update equipment | edit name/description of an on-loan item | duplicate identifier; blank required field | availability and borrowing history unchanged |

### 3.5 Failure and loading states (BR-18, BR-19)

```bash
sudo systemctl stop postgresql      # then press Refresh in the app; screenshot the error message
sudo systemctl start postgresql     # then Refresh again; screenshot "Lists refreshed."
```
This also stops any other PostgreSQL databases you use, so only do it when that is fine.

### 3.6 Still to build, then capture

UC-07 student history, UC-08 equipment history, and UC-09 search/filter/sort are implemented. Each still needs: success, empty versus error, a screenshot of the UI, and a note on the asynchronous loading path (source inspection). See `Lab4_Traceability_and_Evidence.md`.

## 4. Expected-versus-observed table (copy into the evidence document)

| Case | Scenario | Expected | Observed | Screenshot |
|---|---|---|---|---|
| UC-03 | borrow available item, eligible student | one Active row, item unavailable | | |
| UC-03 | restricted student | rejected, no new row | | |
| UC-05 | return active borrowing | row Returned with date, item available | | |
| UC-06 | two items success | two Active rows, two unavailable items | | |
| UC-06 | forced failure | nothing saved | | |
| UC-06 | conflict | nothing saved, lists refresh | | |
| UC-12 | duplicate number (case/space variant) | rejected, no new row | | |
| UC-14 | restrict then return loan | return succeeds | | |
| UC-15 | duplicate identifier | rejected, no new row | | |
| UC-16 | edit on-loan item | availability unchanged | | |
| restart | close and reopen | same data shown | | |

(Add rows for the other cases as you capture them.)

## 5. Before you submit

- [ ] `dotnet build` is clean from a fresh clone (try it in another folder).
- [ ] No password or connection string in any committed file.
- [ ] `git log --oneline` shows meaningful history; everything is pushed.
- [ ] README, diagram, catalog, 14-case suite, traceability matrix and evidence are included.
- [ ] Both partners' full names and student IDs are in the private comment (or your own if working alone).
- [ ] UC-07, UC-08 and UC-09 are built and have evidence, or you accept losing those points (R6, 12%).
