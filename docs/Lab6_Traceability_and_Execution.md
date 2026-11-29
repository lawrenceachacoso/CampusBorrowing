# Lab 6 traceability and execution record

## Baseline and controlled test data

The last committed pre-Lab-6 repository revision was `4dcfeaa` (2026-11-28). No `lab5-submitted` tag is present in the repository, so this identifies the code snapshot, not proof of which revision was submitted. Do not invent a submission tag. Record the final Lab 6 commit and create `lab6-submitted` only after the suite and manual checks have been completed and reviewed.

The xUnit tests fix **D = 2030-01-15** using `FixedBusinessClock`. Each PostgreSQL test creates and drops its own disposable local database. S1–S4 and E1–E7 match the companion Lab 6 fixture. See [`README_Lab6.md`](../README_Lab6.md) for exact execution steps and test isolation details.

## Use-case traceability

| Use case | Related rules | API contracts | Lab 6 scenarios | Actual xUnit implementation |
|---|---|---|---|---|
| UC-01 Catalog | BR-05–07, 10, 19 | API-01 | U01 | `TC6_U01_catalog_and_openapi_contracts` |
| UC-02 Available equipment | BR-10, 19 | API-01 | U02 | `TC6_U02_available_filter_includes_only_available_items` |
| UC-03 Single checkout | BR-08–11, 14–16, 19 | API-10, 13 | U03, E02, E05, E07, E08 | `TC6_U03_single_borrowing_is_returned_and_persisted`; `TC6_E02_limits_allow_exactly_three_and_reject_over_limit_atomically`; `TC6_E05_stale_checkout_and_database_constraint_reject_second_active_item`; E07a–c; `TC6_E08_create_checkout_return_and_fresh_connections_retain_relationships` |
| UC-04 Active borrowings | BR-14, 19 | API-14 | U04 | `TC6_U04_active_borrowings_join_correct_students_and_equipment` |
| UC-05 Return and history | BR-10, 13–14, 19 | API-12, 13 | U05, E08 | `TC6_U05_return_preserves_history_and_repeat_is_conflict`; `TC6_E08_create_checkout_return_and_fresh_connections_retain_relationships` |
| UC-06 Multi-item checkout | BR-08–12, 14–16, 19 | API-11 | U06, E02–E05, E07 | `TC6_U06_multi_checkout_commits_both_records_and_item_states`; `TC6_E02_limits_allow_exactly_three_and_reject_over_limit_atomically`; `TC6_E03_protocol_errors_have_correct_status_and_leave_state_unchanged`; `TC6_E04_postgresql_write_failure_rolls_back_multi_checkout`; `TC6_E05_stale_checkout_and_database_constraint_reject_second_active_item`; E07b–c |
| UC-07 Student history | BR-14, 19 | API-03, 15 | U07 | `TC6_U07_student_history_has_dates_status_and_empty_or_missing_distinctions` |
| UC-08 Equipment history | BR-14, 19 | API-07, 16 | U08 | `TC6_U08_equipment_history_filters_and_distinguishes_empty_or_missing` |
| UC-09 Search and ordering | BR-17, 19 | API-14 | U09, E03 | `TC6_U09_search_filters_and_sorts_deterministically`; `TC6_E03_protocol_errors_have_correct_status_and_leave_state_unchanged` |
| UC-12 Register student | BR-01–02, 16, 19 | API-03, 04 | U12, E01, E08 | `TC6_U12_registers_student_with_identity_defaults_location_and_persistence`; `TC6_E01_normalized_duplicates_are_rejected_by_api_and_postgresql`; `TC6_E08_create_checkout_return_and_fresh_connections_retain_relationships` |
| UC-13 Update student | BR-01–03, 14, 16, 19 | API-02, 03, 05, 15 | U13, E01, E06 | `TC6_U13_searches_and_updates_student_without_changing_borrowing_links`; `TC6_E01_normalized_duplicates_are_rejected_by_api_and_postgresql`; `TC6_E06_optional_fields_clear_and_protected_availability_cannot_be_written` |
| UC-14 Eligibility | BR-04, 08, 13–14, 19 | API-06, 10, 12 | U14 | `TC6_U14_eligibility_transitions_preserve_return_and_block_only_new_checkout` |
| UC-15 Register equipment | BR-05–06, 10, 16, 19 | API-07, 08 | U15, E01, E08 | `TC6_U15_registers_equipment_available_and_rejects_duplicate_identifier`; `TC6_E01_normalized_duplicates_are_rejected_by_api_and_postgresql`; `TC6_E08_create_checkout_return_and_fresh_connections_retain_relationships` |
| UC-16 Update equipment | BR-05–07, 10, 14, 16, 19 | API-07, 09, 16 | U16, E01, E06 | `TC6_U16_updates_descriptive_fields_without_changing_active_state_or_history`; `TC6_E01_normalized_duplicates_are_rejected_by_api_and_postgresql`; `TC6_E06_optional_fields_clear_and_protected_availability_cannot_be_written` |

## API contract coverage

| Contract | Automated scenario(s) | Actual test methods |
|---|---|---|
| API-01 | U01, U02 | `TC6_U01_catalog_and_openapi_contracts`; `TC6_U02_available_filter_includes_only_available_items` |
| API-02 | U13 | `TC6_U13_searches_and_updates_student_without_changing_borrowing_links` |
| API-03 | U07, U12 | Student history test; student registration test |
| API-04 | U12, E01 | Student registration and normalized uniqueness tests |
| API-05 | U13, E01 | Student update and normalized uniqueness tests |
| API-06 | U14 | `TC6_U14_eligibility_transitions_preserve_return_and_block_only_new_checkout` |
| API-07 | U08, U15, U16 | Equipment history, registration, and update tests |
| API-08 | U15, E01 | Equipment registration and normalized uniqueness tests |
| API-09 | U16, E01 | Equipment update and normalized uniqueness tests |
| API-10 | U03, U14, E02, E03, E05, E07, E08 | Single-borrow, eligibility, limits, protocol, stale-state, adapter, and persistence tests |
| API-11 | U06, E02–E05, E07 | Multi-item, limits, protocol, rollback, stale-state, and adapter tests |
| API-12 | U05, U14, E08 | Return/history, eligibility, and persistence tests |
| API-13 | U03, U05 | Single-borrow and return/history tests |
| API-14 | U04, U09, E03 | Active-list, search/order, and protocol tests |
| API-15 | U07, U13 | Student history and update tests |
| API-16 | U08, U16 | Equipment history and update tests |

The U01 case also checks the OpenAPI document version and representative catalog and checkout operations. All routed HTTP scenarios use `WebApplicationFactory<Program>` and a real PostgreSQL test database.

## Implemented edge scenarios

| Scenario | Verification implemented |
|---|---|
| TC6-E01 | Case/whitespace normalized API duplicates and direct PostgreSQL unique-index rejection, followed by fresh counts |
| TC6-E02 | Single and multi-item requests reaching exactly three active borrowings; over-limit multi checkout returns 409 with unchanged rows and equipment availability |
| TC6-E03 | Invalid JSON/fields/date, missing resource, unknown path, unsupported method and business conflict; fresh state counts |
| TC6-E04 | A PostgreSQL trigger records an in-transaction probe and raises on the next item; HTTP 500 is safe and an independent connection confirms probe, rows and item states rolled back |
| TC6-E05 | Competing stale checkout returns 409; direct active duplicate insert is rejected by PostgreSQL's filtered unique index |
| TC6-E06 | Optional contact/description clear to null; invalid and duplicate updates fail; attempt to write protected availability is rejected and active history remains |
| TC6-E07a | Controlled transport exception: client reports unreachable API, receives no HTTP response and sends one request |
| TC6-E07b | Controlled HTTP 500 response: client distinguishes server failure and sends one request |
| TC6-E07c | `outcome_unknown` remains distinct; client gives do-not-retry guidance and sends one request |
| TC6-E08 | Created student/equipment, checkout and return verified through fresh Npgsql connections; actual API process restart is recorded manually per README |

The test doubles in E07 prove only client behavior and retry count. They do not prove PostgreSQL transaction state. E04, E05, and E08 use actual PostgreSQL for persistence claims.

## Execution and defect record

| Run | Result |
|---|---|
| Codex run, 2026-11-29 | Solution build succeeded with 0 warnings/errors. `dotnet test` passed the 3 E07 adapter tests; the 21 PostgreSQL-backed tests were skipped because `CAMPUSBORROWING_TEST_ADMIN` was not configured. No PostgreSQL test database was touched. |
| Linux Mint first PostgreSQL run, 2026-11-29 | 3 tests succeeded and 21 failed during fixture setup with `42P01: relation "Borrowings" does not exist`. The API had loaded the developer's user-secrets connection string after the test host's in-memory override, while the fixture reset its separately created disposable database. The fixture failed before inserting or truncating test rows. The API may have applied pending migrations to the connection it selected. The correction gives the test host's disposable connection an explicit environment override that takes precedence over user-secrets. Retest pending. |
| Codex rerun after connection fix, 2026-11-29 | Test project compiled successfully; 3 adapter tests passed and 21 PostgreSQL tests were skipped because `CAMPUSBORROWING_TEST_ADMIN` is not configured in this environment. The PostgreSQL retest on Linux Mint remains pending. |
| Linux Mint PostgreSQL run after connection fix, 2026-11-29 | 21 tests passed. Three assertions failed: malformed JSON was sent as `text/plain` and correctly received 415; the student-link expectation used the wrong fixture student ID; the descending checkout-date expectation contradicted the repository's deterministic ascending-ID tie-break. The test requests and expectations were corrected in commit `0b28c48`. |
| Linux Mint final PostgreSQL run, 2026-11-29 | **24 passed, 0 failed, 0 skipped**; test duration 53.5 seconds; build succeeded in 81.5 seconds. User confirmed the full run after commit `0b28c48`. |
| Manual acceptance MA6-01 | 2026-11-30. The user observed that the window remained responsive during delayed Refresh. The stopped-API screenshot shows the connection message; the recovery screenshot shows the Students screen after API recovery. See the linked evidence below. |
| Manual acceptance MA6-02 | 2026-11-30. OpenAPI loaded in the browser; independent equipment GET returned HTTP 200; API equipment creation returned HTTP 201 for `EQ-MA6-SYNC-001`; desktop shows `Test Student 500 Updated`; source inspection shows the Application reference and HTTP adapter. See the linked evidence below. |

### Lab 6 evidence index

Place the screenshots in `docs/screenshots/lab6/`, keep their supplied filenames, and add each exact filename and observed result below after the files are collected.

| Evidence | What the image should show | Screenshot filename / observed result |
|---|---|---|
| Automated tests | Final terminal summary: 24 passed, 0 failed, 0 skipped | [lab6- 24 successful.png](screenshots/lab6/lab6-%2024%20successful.png) |
| MA6-01 delayed refresh | Desktop progress bar is visible during the delayed request; user reports the app remained responsive | [lab6-delayed response.png.png](screenshots/lab6/lab6-delayed%20response.png.png) |
| MA6-01 stopped API | Desktop displays “Cannot reach the Campus Borrowing API” after Refresh | [lab 6- api stopped.png](screenshots/lab6/lab%206-%20api%20stopped.png) |
| MA6-01 recovery | Students screen displays the refreshed list after API recovery | [lab6-recovery.png](screenshots/lab6/lab6-recovery.png) |
| MA6-02 OpenAPI | Browser address bar and loaded `/openapi/v1.json` document | [lab6- api documentation.png](screenshots/lab6/lab6-%20api%20documentation.png) |
| MA6-02 independent API request | `curl` equipment request returned HTTP 200 with JSON | [lab 6 independent api request.png](screenshots/lab6/lab%206%20independent%20api%20request.png) |
| MA6-02 API-created test item | `curl` POST returned HTTP 201 for `EQ-MA6-SYNC-001` (`MA6 Sync Test Item`) | [lab6-dsektop sync.png](screenshots/lab6/lab6-dsektop%20sync.png) |
| MA6-02 desktop list | Students screen shows `Test Student 500 Updated` | [lab6-recovery.png](screenshots/lab6/lab6-recovery.png) |
| TC6-E08 restart retrieval | GET for borrowing ID 8 returned HTTP 200 with the borrowing details | [lab6- restart evidence.png](screenshots/lab6/lab6-%20restart%20evidence.png) |
| Source boundary | Desktop references Application and wires repositories through `HttpClient`/`ApiRepositories`; no direct Infrastructure/DbContext match | [lab6- source boundery.png](screenshots/lab6/lab6-%20source%20boundery.png) |

### Corrections made during Lab 6 work

- Request-body JSON now rejects unmapped fields. This prevents an `isAvailable` update from being silently ignored and aligns request binding with the OpenAPI schemas' `additionalProperties: false`.
- The desktop HTTP adapter now maps API error code `outcome_unknown` to `OperationStatus.UnknownOutcome`, preserving the no-retry instruction. Tests assert no automatic second request.
- The API now honors `CAMPUSBORROWING_CONNECTION_STRING` before user-secrets, and the Lab 6 fixture sets it only while the test host starts. This ensures startup migrations and fixture setup both target the unique disposable test database. The final Linux Mint run passed all 24 tests.

Update this record with any discovered failures, their expected/observed result, diagnosis, correction and retest. Do not replace skipped or unrun results with “passed.”
