# Lab 5 baseline and traceability record

## Baseline

The starting point is the CampusBorrowing Lab 4 application and its retained PostgreSQL migrations/history. Before submission, record the exact authentic Lab 4 commit hash from `git log` and tag that commit `lab4-submitted` only if it is the version actually submitted. Do not invent a baseline hash. The Lab 5 revision must be tagged `lab5-submitted` after final verification.

## Requirement map

| Lab 5 requirement | Current implementation | Verification |
|---|---|---|
| API-01–16 and OpenAPI | `src/Api/Program.cs`, `Contracts.cs`, `OpenApiDocument.cs` | Build verified; see execution record and evidence appendix |
| Preserve rules and PostgreSQL writes | API calls existing Application services/repositories and Infrastructure | Build verified; student reports acceptance scenarios passed |
| Atomic multi-item checkout | `CheckOutMultipleService` and existing EF transaction, exposed by API-11 | Student reports passed; evidence pending |
| Avalonia uses HTTP | `src/Desktop/Services/ApiRepositories.cs`; no Desktop reference to Infrastructure | Build verified; student reports integration test passed |
| Unreachable vs HTTP 500 feedback | HTTP adapter maps connection and server failures | Student reports diagnostic test passed; evidence pending |
| T01–T08 | Acceptance reference | Student reports all passed; evidence is partial and linked below |

## T01–T08 execution record

On 2026-11-28, the student reported that all eight tests passed. Screenshots have since been supplied for parts of T01–T07 and are grouped in [`Lab5_Evidence_Appendix.md`](Lab5_Evidence_Appendix.md). T08 screenshots are still missing. Evidence status below reflects what the supplied captures show; the student's broader report remains recorded separately. The existing Lab 4 database did not match the reference fixture, so actual local IDs were used for the T02 eligibility sequence.

| Test | Expected | Observed | Evidence | Status |
|---|---|---|---|---|
| T01 API reads/OpenAPI | Read contracts, empty/missing/wrong-route behavior | Available-equipment query returned HTTP 200 in a supplied capture; other required read/error cases are not pictured; student reports overall pass | [T01 evidence](Lab5_Evidence_Appendix.md#t01--api-reads) | Reported pass; partial evidence |
| T02 student operations | Create/update/eligibility and uniqueness | Captures show create/update, validation and duplicate errors, and eligibility operations; successful post-permission checkout and full DB/restart proof are not pictured | [T02 evidence](Lab5_Evidence_Appendix.md#t02--student-registration-updates-and-eligibility) | Reported pass; partial evidence |
| T03 equipment operations | Create/update while preserving active state | Captures show equipment creation/update and validation/duplicate responses; persistence/state preservation is not fully demonstrated | [T03 evidence](Lab5_Evidence_Appendix.md#t03--equipment-registration-and-updates) | Reported pass; partial evidence |
| T04 single borrow/return | Validation, return, persistence | Capture shows a successful single checkout (ID 13); matching successful return and database readback are not pictured | [T04 evidence](Lab5_Evidence_Appendix.md#t04--single-checkout-and-return) | Reported pass; partial evidence |
| T05 checkout/atomicity | Limit cases, failures leave no partial state | Captures show a successful multi-item request and duplicate-item rejection; no before/after readback proves failed-request atomicity | [T05 evidence](Lab5_Evidence_Appendix.md#t05--multi-item-checkout-and-atomicity) | Reported pass; partial evidence |
| T06 histories/search | Filtering, sorting, empty/missing results | Captures show student/equipment histories, search results, no-match, and invalid-filter outcomes; separate sort/missing cases may still need proof | [T06 evidence](Lab5_Evidence_Appendix.md#t06--borrowing-history-and-search) | Reported pass; partial evidence |
| T07 desktop/API integration | Independent API and refreshed UI | Desktop screenshot and PostgreSQL readback are supplied; the capture does not show the desktop refreshing through the API | [T07 evidence](Lab5_Evidence_Appendix.md#t07--desktop-and-database-evidence) | Reported pass; partial evidence |
| T08 diagnostics/recovery | Distinguish unreachable API from server 500; restart | Student reports expected result; no T08 screenshot supplied | [T08 evidence](Lab5_Evidence_Appendix.md#t08--diagnostics-and-recovery) | Reported pass; evidence pending |

Record failures, diagnosis, correction, and retest honestly. Do not run destructive tests against the only copy of the database. Add the correct student/partner names and IDs in the private submission comment.
