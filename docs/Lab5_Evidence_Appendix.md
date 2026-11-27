# Lab 5 API evidence

The screenshots below were supplied by the student and are kept under their original filenames in `docs/screenshots/lab5/`. They show terminal `curl` requests and HTTP responses, which are appropriate evidence for the API tests. These images document only the results visible in each capture; they do not by themselves prove database persistence, restart behavior, or tests without a supplied image.

## T01 — API reads

Available-equipment request and response:

![Available equipment response](screenshots/lab5/lab5-%20available.png)

T01 also requires evidence for the OpenAPI document, normal student/equipment/borrowing reads, histories, empty history, missing IDs, wrong route, and unsupported method. Those captures were not included in the supplied set.

## T02 — Student registration, updates, and eligibility

Student registration returned `201 Created` with a `Location` header:

![Student creation](screenshots/lab5/lab5%20student%20created.png)

Student update returned `200 OK`:

![Student updated](screenshots/lab5/lab5-updated.png)

Blank-name update rejection returned `400 Bad Request`:

![Blank name rejected](screenshots/lab5/lab5-no%20name%20rejection.png)

Duplicate student-number rejection returned `409 Conflict`:

![Duplicate student number rejected](screenshots/lab5/lab5%20-%20already%20exist%20rejection.png)

The first restriction capture targeted student ID 1 and was later reverted. It is retained for history but is not evidence for the active-borrower sequence:

![Initial restriction attempt on student 1](screenshots/lab5/lab5%2C%20restrict%20student.png)

The later eligibility sequence used student ID 5, which had active borrowing ID 11. The screenshots show restriction, blocked new checkout, return while restricted, and permitting the student again:

![Active borrower restricted](screenshots/lab5/lab5%20active%20borrower%20restricted.png)

![New checkout rejected for restricted student](screenshots/lab5/lab5%20active%20borrower%20issue.png)

![Return accepted while restricted](screenshots/lab5/lab5%20returned%20while%20restricted.png)

![Student permitted again](screenshots/lab5/lab5%20student%20permiteed%20again.png)

An additional blocked-checkout capture targeted student ID 1:

![Checkout rejected for restricted student 1](screenshots/lab5/lab5%20-unable%20to%20borrow.png)

The supplied images do not include the successful checkout after permitting student 5, a separate repeated-same-eligibility response, or fresh PostgreSQL readbacks/restart evidence. The Lab 5 reference dataset (ST-100/Ada Cruz and its E1 loan) was not present in this existing Lab 4 database; the evidence uses the actual IDs returned by this database. Record that dataset variation in the execution record.

## Evidence still needed

- T01: OpenAPI plus remaining read, history, not-found, wrong-route, and wrong-method results.
- T02: successful post-permission checkout, repeated same-eligibility response, PostgreSQL readback before/after, and restart persistence.
- T03–T08: their actual requests/responses and required database, desktop, atomicity, error, and restart evidence.
