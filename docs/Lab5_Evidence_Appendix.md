# Lab 5 API evidence

All 30 Lab 5 screenshots supplied in the workspace have been copied here under their original filenames. Images are grouped below by the test they most closely document, including files named `to4`, `to6`, `to7`, and `to8`.

## T01 — API reads

Available equipment request and response (`200 OK`):

![Available equipment response](screenshots/lab5/lab5-%20available.png)

## T02 — Student registration, updates, and eligibility

Create, update, and validation / duplicate cases:

![Student creation](screenshots/lab5/lab5%20student%20created.png)

![Student update](screenshots/lab5/lab5-updated.png)

![Blank name rejected](screenshots/lab5/lab5-no%20name%20rejection.png)

![Duplicate student number rejected](screenshots/lab5/lab5%20-%20already%20exist%20rejection.png)

Eligibility captures:

![Initial restriction attempt on student 1, later reverted](screenshots/lab5/lab5%2C%20restrict%20student.png)

![Active borrower restricted](screenshots/lab5/lab5%20active%20borrower%20restricted.png)

![New checkout rejected for restricted student](screenshots/lab5/lab5%20active%20borrower%20issue.png)

![Return accepted while student is restricted](screenshots/lab5/lab5%20returned%20while%20restricted.png)

![Student permitted again](screenshots/lab5/lab5%20student%20permiteed%20again.png)

![Same eligibility request](screenshots/lab5/lab5%20same%20eligibility.png)

![Additional restricted-student checkout rejection](screenshots/lab5/lab5%20-unable%20to%20borrow.png)

The initial restriction and additional rejection use student ID 1; the later active-borrower sequence uses student ID 5 and borrowing ID 11. Treat those as separate attempts. The provided Lab 4 database did not match Lab 5's reference fixture, so the actual IDs from the local database were used.

## T03 — Equipment registration and updates

Create a new equipment record, update it, and show validation/duplicate responses:

![Equipment created](screenshots/lab5/lab5%20equipment%20created.png)

![Equipment updated](screenshots/lab5/lab5%20equipment%20update.png)

![Equipment description update](screenshots/lab5/lab5%20description%20update.png)

![Duplicate equipment identifier rejected](screenshots/lab5/lab5%20duplicate%20error.png)

![Missing equipment name rejected](screenshots/lab5/lab%205%20equipment%20name%20rejection.png)

![Malformed equipment request rejected](screenshots/lab5/lab%205%20bad%20request.png)

## T04 — Single checkout and return

Single checkout created successfully (`201 Created`, borrowing ID 13):

![Single borrowing created](screenshots/lab5/to4%20borrow%20created.png)

## T05 — Multi-item checkout and atomicity

Multi-item checkout accepted, and a duplicate equipment item in a multi-item request rejected:

![Multi-item checkout](screenshots/lab5/lab5%20to5%20multi%20check%20out.png)

![Duplicate item rejected in multi-item checkout](screenshots/lab5/lab5%20to5%20duplicate%20item%20reject.png)

The database readback is linked under T07 and shows the borrowing rows present in PostgreSQL.

## T06 — Borrowing history and search

Student history, equipment history, search, no-match, and invalid-filter captures:

![Student history](screenshots/lab5/to6%20student%20history.png)

![Equipment history](screenshots/lab5/to6%20equipment%20history.png)

![Search results](screenshots/lab5/to6%20searh.png)

![No matching records](screenshots/lab5/to6%20no%20match.png)

![Invalid filter response](screenshots/lab5/to6%20invalid%20filter.png)

## T07 — Desktop and database evidence

The desktop app is open and displaying the equipment screen:

![Desktop application](screenshots/lab5/to7%20desktop%20api.png)

PostgreSQL readback showing the students, equipment, and borrowing rows:

![Database readback](screenshots/lab5/to7%20database%20readback.png)

The desktop capture shows the client screen, while the database capture shows persisted records at that moment.

## T08 — Diagnostics and recovery

The first capture shows the API connection refused while it was stopped. The second shows the equipment endpoint returning `200 OK` after the API became available again:

![API unreachable](screenshots/lab5/to8%20api%20unreachable.png)

![API reachable again](screenshots/lab5/to8%20reachable.png)
