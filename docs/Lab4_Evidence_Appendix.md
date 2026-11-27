# Laboratory Activity 4 — Evidence Appendix

This appendix organizes the screenshot files supplied by the student by acceptance case. Copy the supplied images, keeping their original filenames, into `docs/screenshots/lab4/`. The image links below use those names. Captures document the app or database state visible at the time of capture; they do not imply tests beyond what the image shows.

## UC-01 — Equipment catalog

The UI shows the equipment catalog and availability. The database readback lists each equipment row and its availability.

![UC-01 equipment catalog UI](screenshots/lab4/lab4-1.png)

![UC-01 equipment table readback](screenshots/lab4/lab4-2.png)

## UC-02 — Available equipment filter

The available-only filter is enabled and displays the available item.

![UC-02 available-only catalog](screenshots/lab4/lab4-3.png)

## UC-03 — Borrow one item

The screenshots show a successful single checkout and database rows, then a restricted-student rejection and a database readback.

![UC-03 single checkout UI](screenshots/lab4/lab4-4.png)

![UC-03 checkout database readback](screenshots/lab4/lab4-5.png)

![UC-03 restricted student rejection](screenshots/lab4/lab4-6.png)

![UC-03 borrowing rows after rejection](screenshots/lab4/lab4-7.png)

## UC-04 — Active borrowing list

The UI and database captures show active borrowings.

![UC-04 active borrowing list](screenshots/lab4/lab4-8.png)

![UC-04 active borrowing database readback](screenshots/lab4/lab4-9.png)

## UC-05 — Return equipment

The app confirms a return; the database shows the returned date and updated status/availability.

![UC-05 return confirmation](screenshots/lab4/lab4-10.png)

![UC-05 return database readback](screenshots/lab4/lab4-11.png)

## UC-06 — Multi-item checkout

The first pair shows a successful two-item checkout and the persisted rows. The next pair shows the fewer-than-two rejection and a borrowing readback. Additional screenshots show the invalid-date and over-limit messages; these are UI evidence only unless a matching database capture is supplied.

![UC-06 two-item checkout UI](screenshots/lab4/lab4-12.png)

![UC-06 two-item checkout database readback](screenshots/lab4/lab4-13.png)

![UC-06 fewer than two items rejection](screenshots/lab4/lab4-14.png)

![UC-06 borrowing readback after fewer-than-two rejection](screenshots/lab4/lab4-15.png)

![UC-06 available-only item list](screenshots/lab4/lab4-16.png)

![UC-06 equipment list with availability filter off](screenshots/lab4/lab4-16-2.png)

![UC-06 invalid expected return date rejection](screenshots/lab4/lab4-17.png)

![UC-06 borrowing status readback](screenshots/lab4/lab4-18.png)

![UC-06 active-limit rejection](screenshots/lab4/lab4%3F.png)

## UC-07 and UC-08 — Student and equipment histories

These screenshots show empty history selections and returned borrowing results, plus an equipment history with a returned record. The selected student/equipment and related history are visible where the capture includes them.

![UC-07 and UC-08 empty history selections with results](screenshots/lab4/lab4-19.png)

![UC-07 and UC-08 no-history states with search results](screenshots/lab4/lab4-20.png)

![UC-08 returned history, partial view](screenshots/lab4/lab4-returned.png)

![UC-08 returned equipment history](screenshots/lab4/lab4-returned.png.png)

## UC-09 — Search, filter, and sort

These captures show the returned-status filter sorted by expected return date in descending and ascending order, searches by equipment name, student name, and student number, and a database readback for the borrowing records.

![UC-09 returned borrowings by expected date, descending](screenshots/lab4/lab4-returnd%20descending.png)

![UC-09 returned borrowings by expected date, ascending](screenshots/lab4/lab4%20returned%20ascending.png)

![UC-09 equipment-name search](screenshots/lab4/lab4-search%20equipment%20by%20name.png)

![UC-09 student-name search](screenshots/lab4/lab4-search_student_name.png)

![UC-09 student-number search](screenshots/lab4/lab4-search_student_number.png)

![UC-09 borrowing database readback](screenshots/lab4/lab4-search_db.png)

## UC-12 and UC-13 — Register and update students

These captures show a student registration, the matching database row, a duplicate student-number rejection, and an update that keeps the selected student and borrowing history intact. The separate database readback shows the updated student number.

![UC-12 student registration](screenshots/lab4/labb4%20student%20register.png)

![UC-12 student registration database readback](screenshots/lab4/labb4-student%20register%20db.png)

![UC-12 duplicate student number rejection](screenshots/lab4/labb4-dubplicate%20student.png)

![UC-13 student update with unchanged borrowing history](screenshots/lab4/labb4-update%20student%20and%20unchanged%20history.png)

![UC-13 updated student database readback](screenshots/lab4/labb4-studentupdate%20db.png)

## UC-14 — Change borrowing eligibility

The first capture shows a borrow rejection for a student who is not eligible. The second shows a successful return. Together they document those UI outcomes; they do not show the database state before and after the return.

![UC-14 borrow rejected for restricted student](screenshots/lab4/labb4%20restricted%20borrow.png)

![UC-14 return confirmation](screenshots/lab4/labb4%20restricted%20return.png)

## UC-15 and UC-16 — Register and update equipment

These captures show new equipment registration and its database row, a duplicate identifier rejection, and an equipment update with availability and history preserved.

![UC-15 equipment registration](screenshots/lab4/labb4%20equipment%20register.png)

![UC-15 equipment registration database readback](screenshots/lab4/labb4%20equipment%20register%20%20db.png)

![UC-15 duplicate equipment identifier rejection](screenshots/lab4/labb4%20duplicate%20item.png)

![UC-16 equipment update with availability and history unchanged](screenshots/lab4/labb4%20equipment%20update.png)

## Evidence still needed

- UC-02 database readback matching the available-only result.
- UC-06 database readbacks for invalid-date, active-limit rejection, and any other rejection if a claim of “no change” is made. The unavailable-item case was skipped because the unavailable equipment was not selectable in the student's setup.
- UC-09 active-status result (the supplied database images show returned rows), checkout-date ascending/descending, and a clear no-match capture after the duplicate empty message is removed.
- UC-13 duplicate/blank update rejection; UC-14 evidence that a currently borrowed item can still be returned while its student is restricted, plus database readback; UC-16 duplicate/blank update rejection.
- Schema/migration evidence and restart-persistence evidence.

For each case, complete the expected/observed row in `Lab4_Traceability_and_Evidence.md` only after comparing the app result to a fresh PostgreSQL readback. Keep screenshots unchanged under their original filenames.
