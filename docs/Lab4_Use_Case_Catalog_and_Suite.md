# Laboratory Activity 4 — Use-Case Catalog and Adapted Suite

This catalog adapts the supplied actor-level use-case suite to the Campus Equipment Borrowing System. All cases are in the **Campus Equipment Borrowing System**, at **user-goal** level, and have **Laboratory Staff / Equipment Custodian** as primary actor. Students and laboratory staff are stakeholders interested in correct records and preserved history. The system uses PostgreSQL. “Nothing changes” means no unintended data change; write failures must follow BR-18. No include/extend relationship is required for internal validation.

## Use-case catalog

| ID | Name | Classification |
|---|---|---|
| UC-01 | View Equipment Catalog | Required continuation |
| UC-02 | Find Available Equipment | Required continuation |
| UC-03 | Borrow Equipment | Required continuation |
| UC-04 | View Active Borrowings | Required continuation |
| UC-05 | Return Equipment | Required continuation |
| UC-06 | Check Out Multiple Equipment Items | New workflow |
| UC-07 | View Student Borrowing History | New workflow |
| UC-08 | View Equipment Borrowing History | New workflow |
| UC-09 | Search, Filter, and Sort Borrowings | New workflow |
| UC-12 | Register Student | New workflow |
| UC-13 | Update Student Details | New workflow |
| UC-14 | Change Student Eligibility | New workflow |
| UC-15 | Register Equipment | New workflow |
| UC-16 | Update Equipment Details | New workflow |

UC-10 and UC-11 remain deferred as specified in the assignment.

## Adapted use-case suite

### UC-01 — View Equipment Catalog

- **Trigger / preconditions:** Staff opens the equipment catalog; the app is running.
- **Success guarantee:** Current identifiers, names, descriptions, and availability are displayed; no records change.
- **Main flow:** Open catalog → retrieve equipment from PostgreSQL → display each item and availability.
- **Alternative:** No equipment exists; show an explicit empty state.
- **Exception:** Database is unavailable; show an error and allow refresh.
- **Rules:** BR-05–07, BR-10, BR-18–19.
- **Acceptance:** Display agrees with stored equipment and current availability; empty and error states differ (A01).

### UC-02 — Find Available Equipment

- **Trigger / preconditions:** Staff enables the available-only view; app is running.
- **Success guarantee:** Only currently available items are shown; no records change.
- **Main flow:** Enable filter → retrieve current equipment state → display available items.
- **Alternative:** No available items; show an empty result.
- **Exception:** Database failure; show an error and allow refresh.
- **Rules:** BR-10, BR-18–19.
- **Acceptance:** Available items appear and unavailable items do not; no-match and error states differ (A02).

### UC-03 — Borrow Equipment

- **Trigger / preconditions:** Staff submits one student, item, and expected return date; app is running and choices can be selected.
- **Success guarantee:** One active borrowing and the unavailable item state persist together.
- **Main flow:** Select student, item, date → revalidate eligibility, limit, date, and availability → persist → confirm and refresh.
- **Alternative:** Missing, restricted, over-limit, unavailable, or invalid-date request; reject with a reason and make no change.
- **Exception:** Stale state or conflict; reject and refresh. A database failure follows BR-18.
- **Rules:** BR-08–11, BR-14–16, BR-18–19.
- **Acceptance:** Valid issue persists; invalid cases create no row; result survives restart (A03).

### UC-04 — View Active Borrowings

- **Trigger / preconditions:** Staff opens active borrowings; app is running.
- **Success guarantee:** Only active records and their student/equipment identities are displayed; no change is made.
- **Main flow:** Open list → retrieve active records and related identities → display dates and identities.
- **Alternative:** No active records; show an empty state.
- **Exception:** Database failure; show an error and allow refresh.
- **Rules:** BR-14, BR-18–19.
- **Acceptance:** Related records are accurate, returned records excluded, empty/error distinguished (A04).

### UC-05 — Return Equipment

- **Trigger / preconditions:** Staff selects an active borrowing and confirms return.
- **Success guarantee:** The same borrowing is marked returned with an actual local return date, the item becomes available, and history remains.
- **Main flow:** Select active record → verify current status → persist return and availability together → confirm and refresh.
- **Alternative:** Already returned; reject repeat without changing data.
- **Exception:** Missing/stale record; explain and refresh. A database failure follows BR-18.
- **Rules:** BR-10, BR-13–16, BR-18–19.
- **Acceptance:** Returned row and date persist; item is available; history is retained; repeat is rejected (A05).

### UC-06 — Check Out Multiple Equipment Items

- **Trigger / preconditions:** Staff submits a student, at least two distinct items, and one expected return date; app and choices are available.
- **Success guarantee:** One active borrowing per item and all availability changes commit together, or none do.
- **Main flow:** Select student/items/date → revalidate references, eligibility, count, availability, and date → commit all changes in one transaction → confirm and refresh.
- **Alternative:** Duplicate/fewer than two, invalid date, restricted student, limit exceeded, or unavailable/missing item; reject with reason and make no partial change.
- **Exception:** Conflict rejects and refreshes. Known failure saves nothing. Lost commit acknowledgement is unknown until the user reconnects and checks; never auto-retry.
- **Rules:** BR-08–12, BR-15–16, BR-18–19.
- **Acceptance:** Successful multi-issue persists all rows; at-limit succeeds; rejection, forced transaction failure, and conflict leave no partial checkout (A06).

### UC-07 — View Student Borrowing History

- **Trigger / preconditions:** Staff selects a student; app is running and student choices are available.
- **Success guarantee:** Only that student's active and returned borrowings and associated equipment are displayed; no data changes.
- **Main flow:** Select student → asynchronously retrieve related history → display item, checkout date, expected date, status, and actual return date when present.
- **Alternative:** Student has no history; show an empty state. Selecting another student replaces the results.
- **Exception:** Stale/missing selection or database failure; explain and allow reselection or refresh.
- **Rules:** BR-14, BR-18–19.
- **Acceptance:** Histories do not mix across students; active, returned, empty and loading results are correct (A07).

### UC-08 — View Equipment Borrowing History

- **Trigger / preconditions:** Staff selects equipment; app is running and equipment choices are available.
- **Success guarantee:** Only that item's active and returned borrowings and associated students are displayed; no data changes.
- **Main flow:** Select item → asynchronously retrieve related history → display student, checkout date, expected date, status, and actual return date when present.
- **Alternative:** Item has no history; show an empty state. Selecting another item replaces results.
- **Exception:** Stale/missing selection or database failure; explain and allow reselection or refresh.
- **Rules:** BR-14, BR-18–19.
- **Acceptance:** Histories do not mix across items; active, returned, empty and loading results are correct (A08).

### UC-09 — Search, Filter, and Sort Borrowings

- **Trigger / preconditions:** Staff opens borrowing search or enters criteria; app is running.
- **Success guarantee:** Matching student/equipment/date/status records are displayed in the requested order; no data changes.
- **Main flow:** Enter search text/status/sort → asynchronously retrieve matching related records → display results → optionally clear criteria.
- **Alternative:** Criteria can be combined. No match displays an explicit empty state. Clearing restores all records.
- **Exception:** Database failure; show an error and allow retry.
- **Rules:** BR-17–19.
- **Acceptance:** Search student name, student number and equipment name; filter each status; sort both date fields in both directions; combine and clear criteria; stable borrowing ID breaks ties (A09).

### UC-12 — Register Student

- **Trigger / preconditions:** Staff submits the registration form; app is running.
- **Success guarantee:** A student with required name/number and optional contact information is persisted and initially eligible.
- **Main flow:** Enter details → validate required fields and uniqueness → save → confirm and refresh.
- **Alternative:** Blank required field or normalized duplicate number is rejected without insertion.
- **Exception:** Database failure follows BR-18; refresh after recovery.
- **Rules:** BR-01–02, BR-16, BR-18–19.
- **Acceptance:** New student persists across restart; case/space variant duplicate creates no row (A12).

### UC-13 — Update Student Details

- **Trigger / preconditions:** Staff selects an existing student and submits edits.
- **Success guarantee:** Descriptive fields update for the same student; eligibility, borrowing links, and history remain unchanged.
- **Main flow:** Select student → edit name, number, contact → validate → save and refresh.
- **Alternative:** Blank required field or normalized duplicate number is rejected; blank optional contact clears it.
- **Exception:** Missing/stale selection or database failure is reported without claiming success.
- **Rules:** BR-01, BR-03, BR-16, BR-18–19.
- **Acceptance:** Same internal ID and borrowing relationships remain; duplicate update is rejected (A13).

### UC-14 — Change Student Eligibility

- **Trigger / preconditions:** Staff selects a student and permits or restricts borrowing.
- **Success guarantee:** Eligibility persists; restriction blocks new borrowing but neither cancels nor blocks returning current loans.
- **Main flow:** Select student → set choice → save → confirm and refresh.
- **Alternative:** Repeating current choice gives understandable no-change feedback.
- **Exception:** Missing/stale student or database failure is reported.
- **Rules:** BR-04, BR-08, BR-18–19.
- **Acceptance:** Restricted student cannot borrow; existing loans remain returnable; permission change persists (A14).

### UC-15 — Register Equipment

- **Trigger / preconditions:** Staff submits identifier, name, and optional type/description.
- **Success guarantee:** A uniquely identified item is persisted as available with no active borrowing.
- **Main flow:** Enter details → validate fields and normalized uniqueness → save → confirm and refresh.
- **Alternative:** Blank required field or normalized duplicate identifier is rejected without insertion.
- **Exception:** Database failure follows BR-18.
- **Rules:** BR-05–06, BR-10, BR-16, BR-18–19.
- **Acceptance:** New item is available and persists; case/space variant duplicate creates no row (A15).

### UC-16 — Update Equipment Details

- **Trigger / preconditions:** Staff selects an existing item and submits descriptive edits.
- **Success guarantee:** Identifier/name/type/description update for the same item; availability and borrowing history are preserved.
- **Main flow:** Select item → edit descriptive fields → validate uniqueness and required values → save and refresh.
- **Alternative:** Blank required field or normalized duplicate identifier is rejected; blank optional detail clears it.
- **Exception:** Missing/stale item or database failure is reported.
- **Rules:** BR-05, BR-07, BR-10, BR-14, BR-16, BR-18–19.
- **Acceptance:** On-loan item remains unavailable and its history remains linked after edit (A16).

## Open issues

No additional functional issues are known. Manual database verification and evidence capture are tracked separately in `Lab4_Traceability_and_Evidence.md`; only recorded observations should be marked verified.
