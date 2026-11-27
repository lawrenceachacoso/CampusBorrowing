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

On 2026-11-28, the student reported that all eight tests passed. The supplied screenshots cover some T01 and T02 results only. For T03–T08, detailed results and screenshots have not been supplied here, so those results remain student-reported until evidence is attached. See [`Lab5_Evidence_Appendix.md`](Lab5_Evidence_Appendix.md). The existing Lab 4 database did not match the reference fixture; the T02 eligibility sequence used the actual student and borrowing IDs returned by the API, as documented in the appendix.

| Test | Expected | Observed | Evidence | Status |
|---|---|---|---|---|
| T01 API reads/OpenAPI | Read contracts, empty/missing/wrong-route behavior | Available-equipment query returned HTTP 200 in supplied capture; student reports overall pass | [T01 capture and remaining evidence list](Lab5_Evidence_Appendix.md#t01--api-reads) | Reported pass; partial evidence |
| T02 student operations | Create/update/eligibility and uniqueness | Supplied captures show 201 create, 200 update, 400 blank-name rejection, 409 duplicate, restricted-borrow rejection, return while restricted, and permit; student reports overall pass | [T02 captures and remaining evidence list](Lab5_Evidence_Appendix.md#t02--student-registration-updates-and-eligibility) | Reported pass; partial evidence |
| T03 equipment operations | Create/update while preserving active state | Student reports expected results; detailed results not supplied | Evidence pending | Reported pass; evidence pending |
| T04 single borrow/return | Validation, return, persistence | Student reports expected results; detailed results not supplied | Evidence pending | Reported pass; evidence pending |
| T05 checkout/atomicity | Limit cases, failures leave no partial state | Student reports expected results; detailed results not supplied | Evidence pending | Reported pass; evidence pending |
| T06 histories/search | Filtering, sorting, empty/missing results | Student reports expected results; detailed results not supplied | Evidence pending | Reported pass; evidence pending |
| T07 desktop/API integration | Independent API and refreshed UI | Student reports expected results; detailed results not supplied | Evidence pending | Reported pass; evidence pending |
| T08 diagnostics/recovery | Distinguish unreachable API from server 500; restart | Student reports expected results; detailed results not supplied | Evidence pending | Reported pass; evidence pending |

Record failures, diagnosis, correction, and retest honestly. Do not run destructive tests against the only copy of the database. Add the correct student/partner names and IDs in the private submission comment.
