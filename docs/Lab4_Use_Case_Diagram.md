# Laboratory Activity 4 — Use-Case Diagram

The primary actor for every included use case is the **Laboratory Staff / Equipment Custodian**. Student and equipment records are managed by staff; students are stakeholders, not application actors. The diagram includes the fourteen required cases and omits deferred UC-10/11. Internal validations are described as branches, not separate use cases.

```mermaid
flowchart LR
  custodian[Laboratory Staff / Equipment Custodian]
  subgraph system[Campus Equipment Borrowing System]
    UC01([UC-01 View Equipment Catalog])
    UC02([UC-02 Find Available Equipment])
    UC03([UC-03 Borrow Equipment])
    UC04([UC-04 View Active Borrowings])
    UC05([UC-05 Return Equipment])
    UC06([UC-06 Check Out Multiple Items])
    UC07([UC-07 View Student Borrowing History])
    UC08([UC-08 View Equipment Borrowing History])
    UC09([UC-09 Search, Filter, and Sort Borrowings])
    UC12([UC-12 Register Student])
    UC13([UC-13 Update Student Details])
    UC14([UC-14 Change Student Eligibility])
    UC15([UC-15 Register Equipment])
    UC16([UC-16 Update Equipment Details])
  end
  custodian --- UC01
  custodian --- UC02
  custodian --- UC03
  custodian --- UC04
  custodian --- UC05
  custodian --- UC06
  custodian --- UC07
  custodian --- UC08
  custodian --- UC09
  custodian --- UC12
  custodian --- UC13
  custodian --- UC14
  custodian --- UC15
  custodian --- UC16
```

No include/extend relationships are required: validation, refresh, and failure handling are steps or branches within each user goal.
