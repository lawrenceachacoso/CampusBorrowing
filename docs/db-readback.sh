#!/usr/bin/env bash
# Prints the three tables so you can screenshot the database state after each use case.
# Usage (from the solution root):  bash docs/db-readback.sh
# It asks for the campus_app password once. No password is stored in this file.
psql -h localhost -U campus_app -d campusborrowing \
  -c 'SELECT "Id","StudentNumber","Name","ContactInfo","IsAllowedToBorrow" FROM "Students" ORDER BY "Id";' \
  -c 'SELECT "Id","Identifier","Name","Type","Description","Availability" FROM "Equipment" ORDER BY "Id";' \
  -c 'SELECT "Id","StudentId","EquipmentId","BorrowDate","ExpectedReturnDate","ReturnedAt","Status" FROM "Borrowings" ORDER BY "Id";'
