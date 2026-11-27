# Lab 5 baseline and traceability record

## Baseline

The starting point is the CampusBorrowing Lab 4 application and its retained PostgreSQL migrations/history. Before submission, record the exact authentic Lab 4 commit hash from `git log` and tag that commit `lab4-submitted` only if it is the version actually submitted. Do not invent a baseline hash. The Lab 5 revision must be tagged `lab5-submitted` after final verification.

## Requirement map

| Lab 5 requirement | Current implementation | Verification |
|---|---|---|
| API-01–16 and OpenAPI | `src/Api/Program.cs`, `Contracts.cs`, `OpenApiDocument.cs` | Build verified; see execution record and evidence appendix |
| Preserve rules and PostgreSQL writes | API calls existing Application services/repositories and Infrastructure | Build verified; student reports acceptance scenarios passed |
| Atomic multi-item checkout | `CheckOutMultipleService` and existing EF transaction, exposed by API-11 | Student reports passed; see T05 evidence |
| Avalonia uses HTTP | `src/Desktop/Services/ApiRepositories.cs`; no Desktop reference to Infrastructure | Build verified; student reports integration test passed |
| Unreachable vs HTTP 500 feedback | HTTP adapter maps connection and server failures | Student reports diagnostic test passed; see T08 evidence |
| T01–T08 | Acceptance reference | Student reports all passed; screenshots are organized in the evidence appendix |

## T01–T08 execution record

On 2026-11-28, the student reported that all eight tests passed. Screenshots for T01–T08 are grouped in [`Lab5_Evidence_Appendix.md`](Lab5_Evidence_Appendix.md). The existing Lab 4 database did not match the reference fixture, so actual local IDs were used for the T02 eligibility sequence.

| Test | Expected | Observed | Evidence | Status |
|---|---|---|---|---|
| T01 API reads/OpenAPI | Read contracts, empty/missing/wrong-route behavior | Available-equipment query returned HTTP 200; student reports overall pass | [T01 evidence](Lab5_Evidence_Appendix.md#t01--api-reads) | Reported pass; screenshots linked |
| T02 student operations | Create/update/eligibility and uniqueness | Captures show create/update, validation, duplicate, and eligibility operations; student reports overall pass | [T02 evidence](Lab5_Evidence_Appendix.md#t02--student-registration-updates-and-eligibility) | Reported pass; screenshots linked |
| T03 equipment operations | Create/update while preserving active state | Captures show equipment creation/update and validation/duplicate responses; student reports overall pass | [T03 evidence](Lab5_Evidence_Appendix.md#t03--equipment-registration-and-updates) | Reported pass; screenshots linked |
| T04 single borrow/return | Validation, return, persistence | Capture shows a successful single checkout (ID 13); student reports overall pass | [T04 evidence](Lab5_Evidence_Appendix.md#t04--single-checkout-and-return) | Reported pass; screenshots linked |
| T05 checkout/atomicity | Limit cases, failures leave no partial state | Captures show a successful multi-item request and duplicate-item rejection; student reports overall pass | [T05 evidence](Lab5_Evidence_Appendix.md#t05--multi-item-checkout-and-atomicity) | Reported pass; screenshots linked |
| T06 histories/search | Filtering, sorting, empty/missing results | Captures show student/equipment histories, search results, no-match, and invalid-filter outcomes; student reports overall pass | [T06 evidence](Lab5_Evidence_Appendix.md#t06--borrowing-history-and-search) | Reported pass; screenshots linked |
| T07 desktop/API integration | Independent API and refreshed UI | Desktop screenshot and PostgreSQL readback supplied; student reports overall pass | [T07 evidence](Lab5_Evidence_Appendix.md#t07--desktop-and-database-evidence) | Reported pass; screenshots linked |
| T08 diagnostics/recovery | Distinguish unreachable API from server 500; restart | Captures show connection refused while API was stopped and HTTP 200 after recovery; student reports overall pass | [T08 evidence](Lab5_Evidence_Appendix.md#t08--diagnostics-and-recovery) | Reported pass; screenshots linked |

Record failures, diagnosis, correction, and retest honestly. Do not run destructive tests against the only copy of the database. Add the correct student/partner names and IDs in the private submission comment.
