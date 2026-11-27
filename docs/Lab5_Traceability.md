# Lab 5 baseline and traceability record

## Baseline

The starting point is the CampusBorrowing Lab 4 application and its retained PostgreSQL migrations/history. Before submission, record the exact authentic Lab 4 commit hash from `git log` and tag that commit `lab4-submitted` only if it is the version actually submitted. Do not invent a baseline hash. The Lab 5 repository revision must be tagged `lab5-submitted` after verification.

## Requirement map

| Lab 5 requirement | Current implementation | Verification |
|---|---|---|
| API-01–16 and OpenAPI | `src/Api/Program.cs`, `Contracts.cs`, `OpenApiDocument.cs` | Solution build verified; HTTP contract and database behavior not exercised |
| Preserve rules and PostgreSQL writes | API calls existing Application services/repositories and Infrastructure | Solution build verified; API mutation cases not run |
| Atomic multi-item checkout | `CheckOutMultipleService` and existing EF transaction, exposed by API-11 | Not run through API |
| Avalonia uses HTTP | `src/Desktop/Services/ApiRepositories.cs`; no Desktop reference to Infrastructure | Solution build verified; runtime not run |
| Unreachable vs HTTP 500 feedback | HTTP adapter needs end-to-end verification and may need clearer presentation mapping | Not verified |
| T01–T08 | Acceptance reference | All not run for Lab 5 |

## T01–T08 execution record

| Test | Expected | Observed | Evidence | Status |
|---|---|---|---|---|
| T01 API reads/OpenAPI | Read contracts, empty/missing/wrong-route behavior | | | Not run |
| T02 student operations | Create/update/eligibility and uniqueness | | | Not run |
| T03 equipment operations | Create/update while preserving active state | | | Not run |
| T04 single borrow/return | Validation, return, persistence | | | Not run |
| T05 checkout/atomicity | Limit cases, failures leave no partial state | | | Not run |
| T06 histories/search | Filtering, sorting, empty/missing results | | | Not run |
| T07 desktop/API integration | Independent API and refreshed UI | | | Not run |
| T08 diagnostics/recovery | Distinguish unreachable API from server 500; restart | | | Not run |

Record failures, diagnosis, correction, and retest honestly. Do not run destructive tests against the only copy of the database. No student names, IDs, or partner details are inferred here; add the correct identifying information in the private submission comment.
